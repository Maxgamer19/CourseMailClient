using CourseMailClient.Core;
using Microsoft.Data.Sqlite;

namespace CourseMailClient.Data;

public sealed class DatabaseManager
{
    private static readonly Lazy<DatabaseManager> instance =
        new(() => new DatabaseManager(AppPaths.DatabaseFile));

    public static DatabaseManager Instance => instance.Value;

    private readonly string connectionString;
    private readonly object writeLock = new();

    private DatabaseManager(string databasePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath));

        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true
        }.ToString();

        CreateSchema();
    }

    public SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();

        // Вбудований LOWER у SQLite працює лише з латиницею, тому для пошуку кирилицею додаємо свою функцію
        connection.CreateFunction("ulower", (string text) => text?.ToLowerInvariant());
        return connection;
    }

    public T RunInTransaction<T>(Func<SqliteConnection, SqliteTransaction, T> work)
    {
        // Записи йдуть по черзі, щоб фонове отримання пошти і дії користувача не заважали одне одному
        lock (writeLock)
        {
            using var connection = OpenConnection();
            using var transaction = connection.BeginTransaction();
            try
            {
                var result = work(connection, transaction);
                transaction.Commit();
                return result;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }

    public void RunInTransaction(Action<SqliteConnection, SqliteTransaction> work)
    {
        RunInTransaction<object>((connection, transaction) =>
        {
            work(connection, transaction);
            return null;
        });
    }

    private void CreateSchema()
    {
        using var connection = OpenConnection();
        connection.Command("PRAGMA journal_mode=WAL;").ExecuteNonQuery();
        connection.Command(Schema).ExecuteNonQuery();
    }

    private const string Schema = @"
CREATE TABLE IF NOT EXISTS Accounts (
    Id               INTEGER PRIMARY KEY AUTOINCREMENT,
    Email            TEXT NOT NULL UNIQUE,
    DisplayName      TEXT NOT NULL DEFAULT '',
    Signature        TEXT NOT NULL DEFAULT '',
    IncomingProtocol TEXT NOT NULL,
    ImapHost TEXT, ImapPort INTEGER, ImapSecurity TEXT,
    Pop3Host TEXT, Pop3Port INTEGER, Pop3Security TEXT,
    SmtpHost TEXT, SmtpPort INTEGER, SmtpSecurity TEXT
);

CREATE TABLE IF NOT EXISTS Folders (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    AccountId INTEGER NOT NULL REFERENCES Accounts(Id) ON DELETE CASCADE,
    Name      TEXT NOT NULL,
    Type      TEXT NOT NULL,
    UNIQUE (AccountId, Name)
);

CREATE TABLE IF NOT EXISTS Messages (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    AccountId   INTEGER NOT NULL REFERENCES Accounts(Id) ON DELETE CASCADE,
    FolderId    INTEGER NOT NULL REFERENCES Folders(Id),
    MessageId   TEXT NOT NULL DEFAULT '',
    FromAddress TEXT NOT NULL DEFAULT '',
    Subject     TEXT NOT NULL DEFAULT '',
    Body        TEXT NOT NULL DEFAULT '',
    IsHtml      INTEGER NOT NULL DEFAULT 0,
    Date        TEXT NOT NULL,
    IsRead      INTEGER NOT NULL DEFAULT 0,
    Importance  INTEGER NOT NULL DEFAULT 1,
    Category    TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS Recipients (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    MessageDbId INTEGER NOT NULL REFERENCES Messages(Id) ON DELETE CASCADE,
    Address     TEXT NOT NULL,
    Kind        TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Attachments (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    MessageDbId INTEGER NOT NULL REFERENCES Messages(Id) ON DELETE CASCADE,
    FileName    TEXT NOT NULL,
    ContentType TEXT NOT NULL,
    Size        INTEGER NOT NULL,
    FilePath    TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Rules (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    Text      TEXT NOT NULL,
    IsEnabled INTEGER NOT NULL DEFAULT 1
);

CREATE INDEX IF NOT EXISTS IX_Messages_Folder_Date ON Messages(FolderId, Date DESC);
CREATE INDEX IF NOT EXISTS IX_Messages_MessageId ON Messages(AccountId, MessageId);
CREATE INDEX IF NOT EXISTS IX_Recipients_Message ON Recipients(MessageDbId);
CREATE INDEX IF NOT EXISTS IX_Attachments_Message ON Attachments(MessageDbId);
";
}
