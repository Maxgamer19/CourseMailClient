using CourseMailClient.Models;
using CourseMailClient.Rules;
using Microsoft.Data.Sqlite;

namespace CourseMailClient.Data;

public class FolderRepository : IFolderLookup
{
    private readonly DatabaseManager db;

    public FolderRepository(DatabaseManager db)
    {
        this.db = db;
    }

    public List<Folder> GetByAccount(int accountId)
    {
        using var connection = db.OpenConnection();
        using var reader = connection.Command(@"
            SELECT f.Id, f.AccountId, f.Name, f.Type,
                   (SELECT COUNT(*) FROM Messages m WHERE m.FolderId = f.Id AND m.IsRead = 0) AS Unread
            FROM Folders f
            WHERE f.AccountId = $accountId
            ORDER BY CASE f.Type
                WHEN 'Inbox' THEN 0 WHEN 'Drafts' THEN 1 WHEN 'Sent' THEN 2
                WHEN 'Trash' THEN 4 ELSE 3 END, f.Name")
            .With("$accountId", accountId)
            .ExecuteReader();

        var result = new List<Folder>();
        while (reader.Read())
        {
            var folder = ReadFolder(reader);
            folder.UnreadCount = reader.GetInt32(reader.GetOrdinal("Unread"));
            result.Add(folder);
        }
        return result;
    }

    public Folder GetByType(int accountId, FolderType type)
    {
        using var connection = db.OpenConnection();
        using var reader = connection.Command(
                "SELECT * FROM Folders WHERE AccountId = $accountId AND Type = $type LIMIT 1")
            .With("$accountId", accountId)
            .With("$type", type.ToString())
            .ExecuteReader();

        return reader.Read() ? ReadFolder(reader) : null;
    }

    public Folder GetById(int id)
    {
        using var connection = db.OpenConnection();
        using var reader = connection.Command("SELECT * FROM Folders WHERE Id = $id")
            .With("$id", id)
            .ExecuteReader();

        return reader.Read() ? ReadFolder(reader) : null;
    }

    public Folder FindByName(int accountId, string name)
    {
        using var connection = db.OpenConnection();
        using var reader = connection.Command(
                "SELECT * FROM Folders WHERE AccountId = $accountId AND Name = $name COLLATE NOCASE")
            .With("$accountId", accountId)
            .With("$name", name)
            .ExecuteReader();

        return reader.Read() ? ReadFolder(reader) : null;
    }

    public int? FindFolderId(int accountId, string folderName)
    {
        return FindByName(accountId, folderName)?.Id;
    }

    public int Insert(Folder folder)
    {
        return db.RunInTransaction((connection, transaction) => Insert(folder, connection, transaction));
    }

    public int Insert(Folder folder, SqliteConnection connection, SqliteTransaction transaction)
    {
        return connection.Command(
                "INSERT INTO Folders (AccountId, Name, Type) VALUES ($accountId, $name, $type)", transaction)
            .With("$accountId", folder.AccountId)
            .With("$name", folder.Name)
            .With("$type", folder.Type.ToString())
            .InsertAndGetId();
    }

    public void CreateSystemFolders(int accountId, SqliteConnection connection, SqliteTransaction transaction)
    {
        Insert(new Folder { AccountId = accountId, Name = "Вхідні", Type = FolderType.Inbox }, connection, transaction);
        Insert(new Folder { AccountId = accountId, Name = "Надіслані", Type = FolderType.Sent }, connection, transaction);
        Insert(new Folder { AccountId = accountId, Name = "Чернетки", Type = FolderType.Drafts }, connection, transaction);
        Insert(new Folder { AccountId = accountId, Name = "Кошик", Type = FolderType.Trash }, connection, transaction);
    }

    private static Folder ReadFolder(SqliteDataReader reader)
    {
        return new Folder
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            AccountId = reader.GetInt32(reader.GetOrdinal("AccountId")),
            Name = reader.GetStringOrEmpty("Name"),
            Type = Enum.Parse<FolderType>(reader.GetStringOrEmpty("Type"))
        };
    }
}
