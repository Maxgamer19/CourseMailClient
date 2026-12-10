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
        return connection;
    }

    public T RunInTransaction<T>(Func<SqliteConnection, SqliteTransaction, T> work)
    {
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
";
}
