using CourseMailClient.Models;
using Microsoft.Data.Sqlite;

namespace CourseMailClient.Data;

public class MessageRepository
{
    private const string HeaderColumns = @"
        m.Id, m.AccountId, m.FolderId, m.MessageId, m.FromAddress, m.Subject, m.Date,
        m.IsRead, m.Importance, m.Category, m.IsHtml,
        (SELECT COUNT(*) FROM Attachments a WHERE a.MessageDbId = m.Id) AS AttachmentCount";

    private readonly DatabaseManager db;

    public MessageRepository(DatabaseManager db)
    {
        this.db = db;
    }

    // Для списку беремо тільки заголовки: тіло і вкладення підвантажуються, коли лист відкривають
    public List<EmailMessage> GetHeaders(int folderId)
    {
        using var connection = db.OpenConnection();
        using var reader = connection.Command(
                $"SELECT {HeaderColumns} FROM Messages m WHERE m.FolderId = $folderId ORDER BY m.Date DESC")
            .With("$folderId", folderId)
            .ExecuteReader();

        return ReadHeaders(reader);
    }

    public List<EmailMessage> Search(int accountId, string text)
    {
        using var connection = db.OpenConnection();
        using var reader = connection.Command($@"
                SELECT {HeaderColumns} FROM Messages m
                WHERE m.AccountId = $accountId
                  AND (ulower(m.FromAddress) LIKE $pattern OR ulower(m.Subject) LIKE $pattern
                       OR ulower(m.Body) LIKE $pattern)
                ORDER BY m.Date DESC")
            .With("$accountId", accountId)
            .With("$pattern", "%" + text.ToLowerInvariant() + "%")
            .ExecuteReader();

        return ReadHeaders(reader);
    }

    public EmailMessage GetFull(int id)
    {
        using var connection = db.OpenConnection();

        EmailMessage message;
        using (var reader = connection.Command($"SELECT {HeaderColumns}, m.Body FROM Messages m WHERE m.Id = $id")
                   .With("$id", id)
                   .ExecuteReader())
        {
            if (!reader.Read()) return null;
            message = ReadHeader(reader);
            message.Body = reader.GetStringOrEmpty("Body");
        }

        using (var reader = connection.Command("SELECT Address, Kind FROM Recipients WHERE MessageDbId = $id")
                   .With("$id", id)
                   .ExecuteReader())
        {
            while (reader.Read())
            {
                var address = reader.GetString(0);
                if (reader.GetString(1) == "Cc") message.Cc.Add(address);
                else message.To.Add(address);
            }
        }

        message.Attachments = GetAttachments(connection, id);
        return message;
    }

    // Листи, до яких застосовуються правила: вхідні та користувацькі папки
    public List<EmailMessage> GetForRules()
    {
        using var connection = db.OpenConnection();
        using var reader = connection.Command($@"
                SELECT {HeaderColumns}, m.Body FROM Messages m
                JOIN Folders f ON f.Id = m.FolderId
                WHERE f.Type IN ('Inbox', 'Custom')")
            .ExecuteReader();

        var result = new List<EmailMessage>();
        while (reader.Read())
        {
            var message = ReadHeader(reader);
            message.Body = reader.GetStringOrEmpty("Body");
            result.Add(message);
        }
        return result;
    }

    public bool ExistsByMessageId(int accountId, string messageId)
    {
        using var connection = db.OpenConnection();
        var count = connection.Command(
                "SELECT COUNT(*) FROM Messages WHERE AccountId = $accountId AND MessageId = $messageId")
            .With("$accountId", accountId)
            .With("$messageId", messageId)
            .ExecuteScalar();

        return Convert.ToInt32(count) > 0;
    }

    public int Save(EmailMessage message)
    {
        return db.RunInTransaction((connection, transaction) => Save(message, connection, transaction));
    }

    // Лист, одержувачі та вкладення записуються разом в одній транзакції
    public int Save(EmailMessage message, SqliteConnection connection, SqliteTransaction transaction)
    {
        if (message.Id == 0)
        {
            var insert = connection.Command(@"
                INSERT INTO Messages (AccountId, FolderId, MessageId, FromAddress, Subject, Body,
                    IsHtml, Date, IsRead, Importance, Category)
                VALUES ($accountId, $folderId, $messageId, $from, $subject, $body,
                    $isHtml, $date, $isRead, $importance, $category)", transaction);
            AddMessageParameters(insert, message);
            message.Id = insert.InsertAndGetId();
        }
        else
        {
            var update = connection.Command(@"
                UPDATE Messages SET AccountId = $accountId, FolderId = $folderId, MessageId = $messageId,
                    FromAddress = $from, Subject = $subject, Body = $body, IsHtml = $isHtml, Date = $date,
                    IsRead = $isRead, Importance = $importance, Category = $category
                WHERE Id = $id", transaction);
            AddMessageParameters(update, message);
            update.With("$id", message.Id).ExecuteNonQuery();

            connection.Command("DELETE FROM Recipients WHERE MessageDbId = $id", transaction)
                .With("$id", message.Id).ExecuteNonQuery();
            connection.Command("DELETE FROM Attachments WHERE MessageDbId = $id", transaction)
                .With("$id", message.Id).ExecuteNonQuery();
        }

        foreach (var address in message.To)
            InsertRecipient(connection, transaction, message.Id, address, "To");
        foreach (var address in message.Cc)
            InsertRecipient(connection, transaction, message.Id, address, "Cc");

        foreach (var attachment in message.Attachments)
        {
            attachment.Id = connection.Command(@"
                    INSERT INTO Attachments (MessageDbId, FileName, ContentType, Size, FilePath)
                    VALUES ($messageId, $name, $type, $size, $path)", transaction)
                .With("$messageId", message.Id)
                .With("$name", attachment.FileName)
                .With("$type", attachment.ContentType)
                .With("$size", attachment.Size)
                .With("$path", attachment.FilePath)
                .InsertAndGetId();
        }

        return message.Id;
    }

    public void SaveMany(IEnumerable<EmailMessage> messages)
    {
        db.RunInTransaction((connection, transaction) =>
        {
            foreach (var message in messages)
                Save(message, connection, transaction);
        });
    }

    public void UpdateOrganization(EmailMessage message)
    {
        db.RunInTransaction((connection, transaction) =>
        {
            connection.Command(@"
                    UPDATE Messages SET FolderId = $folderId, Category = $category,
                        Importance = $importance, IsRead = $isRead
                    WHERE Id = $id", transaction)
                .With("$folderId", message.FolderId)
                .With("$category", message.Category)
                .With("$importance", (int)message.Importance)
                .With("$isRead", message.IsRead ? 1 : 0)
                .With("$id", message.Id)
                .ExecuteNonQuery();
        });
    }

    public void MoveToFolder(int messageId, int folderId) => UpdateField(messageId, "FolderId", folderId);
    public void SetCategory(int messageId, string category) => UpdateField(messageId, "Category", category ?? "");
    public void SetImportance(int messageId, Importance importance) => UpdateField(messageId, "Importance", (int)importance);
    public void SetRead(int messageId, bool isRead) => UpdateField(messageId, "IsRead", isRead ? 1 : 0);

    public List<AttachmentInfo> Delete(int messageId)
    {
        return db.RunInTransaction((connection, transaction) =>
        {
            var attachments = GetAttachments(connection, messageId, transaction);
            connection.Command("DELETE FROM Messages WHERE Id = $id", transaction)
                .With("$id", messageId)
                .ExecuteNonQuery();
            return attachments;
        });
    }

    private void UpdateField(int messageId, string column, object value)
    {
        db.RunInTransaction((connection, transaction) =>
        {
            connection.Command($"UPDATE Messages SET {column} = $value WHERE Id = $id", transaction)
                .With("$value", value)
                .With("$id", messageId)
                .ExecuteNonQuery();
        });
    }

    private static void InsertRecipient(SqliteConnection connection, SqliteTransaction transaction,
        int messageId, string address, string kind)
    {
        connection.Command(
                "INSERT INTO Recipients (MessageDbId, Address, Kind) VALUES ($messageId, $address, $kind)",
                transaction)
            .With("$messageId", messageId)
            .With("$address", address)
            .With("$kind", kind)
            .ExecuteNonQuery();
    }

    private static List<AttachmentInfo> GetAttachments(SqliteConnection connection, int messageId,
        SqliteTransaction transaction = null)
    {
        using var reader = connection.Command(
                "SELECT * FROM Attachments WHERE MessageDbId = $id ORDER BY Id", transaction)
            .With("$id", messageId)
            .ExecuteReader();

        var result = new List<AttachmentInfo>();
        while (reader.Read())
        {
            result.Add(new AttachmentInfo
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                FileName = reader.GetStringOrEmpty("FileName"),
                ContentType = reader.GetStringOrEmpty("ContentType"),
                Size = reader.GetInt64(reader.GetOrdinal("Size")),
                FilePath = reader.GetStringOrEmpty("FilePath")
            });
        }
        return result;
    }

    private static void AddMessageParameters(SqliteCommand command, EmailMessage message)
    {
        command.With("$accountId", message.AccountId)
            .With("$folderId", message.FolderId)
            .With("$messageId", message.MessageId)
            .With("$from", message.From)
            .With("$subject", message.Subject)
            .With("$body", message.Body)
            .With("$isHtml", message.IsHtml ? 1 : 0)
            .With("$date", SqliteExtensions.ToDbDate(message.Date))
            .With("$isRead", message.IsRead ? 1 : 0)
            .With("$importance", (int)message.Importance)
            .With("$category", message.Category);
    }

    private static List<EmailMessage> ReadHeaders(SqliteDataReader reader)
    {
        var result = new List<EmailMessage>();
        while (reader.Read())
            result.Add(ReadHeader(reader));
        return result;
    }

    private static EmailMessage ReadHeader(SqliteDataReader reader)
    {
        return new EmailMessage
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            AccountId = reader.GetInt32(reader.GetOrdinal("AccountId")),
            FolderId = reader.GetInt32(reader.GetOrdinal("FolderId")),
            MessageId = reader.GetStringOrEmpty("MessageId"),
            From = reader.GetStringOrEmpty("FromAddress"),
            Subject = reader.GetStringOrEmpty("Subject"),
            Date = SqliteExtensions.FromDbDate(reader.GetStringOrEmpty("Date")),
            IsRead = reader.GetIntOrZero("IsRead") == 1,
            IsHtml = reader.GetIntOrZero("IsHtml") == 1,
            Importance = (Importance)reader.GetIntOrZero("Importance"),
            Category = reader.GetStringOrEmpty("Category"),
            AttachmentCount = reader.GetIntOrZero("AttachmentCount")
        };
    }
}
