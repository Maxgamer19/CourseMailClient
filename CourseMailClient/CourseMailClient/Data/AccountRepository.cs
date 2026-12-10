using CourseMailClient.Models;
using Microsoft.Data.Sqlite;

namespace CourseMailClient.Data;

public class AccountRepository
{
    private readonly DatabaseManager db;

    public AccountRepository(DatabaseManager db)
    {
        this.db = db;
    }

    public List<Account> GetAll()
    {
        using var connection = db.OpenConnection();
        using var reader = connection.Command("SELECT * FROM Accounts ORDER BY Id").ExecuteReader();

        var result = new List<Account>();
        while (reader.Read())
            result.Add(ReadAccount(reader));
        return result;
    }

    public Account GetById(int id)
    {
        using var connection = db.OpenConnection();
        using var reader = connection.Command("SELECT * FROM Accounts WHERE Id = $id")
            .With("$id", id)
            .ExecuteReader();

        return reader.Read() ? ReadAccount(reader) : null;
    }

    public int Insert(Account account, SqliteConnection connection, SqliteTransaction transaction)
    {
        var command = connection.Command(@"
            INSERT INTO Accounts (Email, DisplayName, Signature, IncomingProtocol,
                ImapHost, ImapPort, ImapSecurity, Pop3Host, Pop3Port, Pop3Security,
                SmtpHost, SmtpPort, SmtpSecurity)
            VALUES ($email, $name, $signature, $protocol,
                $imapHost, $imapPort, $imapSecurity, $pop3Host, $pop3Port, $pop3Security,
                $smtpHost, $smtpPort, $smtpSecurity)", transaction);

        AddParameters(command, account);
        return command.InsertAndGetId();
    }

    public void Update(Account account)
    {
        db.RunInTransaction((connection, transaction) =>
        {
            var command = connection.Command(@"
                UPDATE Accounts SET Email = $email, DisplayName = $name, Signature = $signature,
                    IncomingProtocol = $protocol,
                    ImapHost = $imapHost, ImapPort = $imapPort, ImapSecurity = $imapSecurity,
                    Pop3Host = $pop3Host, Pop3Port = $pop3Port, Pop3Security = $pop3Security,
                    SmtpHost = $smtpHost, SmtpPort = $smtpPort, SmtpSecurity = $smtpSecurity
                WHERE Id = $id", transaction);

            AddParameters(command, account);
            command.With("$id", account.Id).ExecuteNonQuery();
        });
    }

    private static void AddParameters(SqliteCommand command, Account account)
    {
        command.With("$email", account.Email)
            .With("$name", account.DisplayName)
            .With("$signature", account.Signature)
            .With("$protocol", account.IncomingProtocol.ToString())
            .With("$imapHost", account.Imap.Host)
            .With("$imapPort", account.Imap.Port)
            .With("$imapSecurity", account.Imap.Security.ToString())
            .With("$pop3Host", account.Pop3.Host)
            .With("$pop3Port", account.Pop3.Port)
            .With("$pop3Security", account.Pop3.Security.ToString())
            .With("$smtpHost", account.Smtp.Host)
            .With("$smtpPort", account.Smtp.Port)
            .With("$smtpSecurity", account.Smtp.Security.ToString());
    }

    private static Account ReadAccount(SqliteDataReader reader)
    {
        return new Account
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Email = reader.GetStringOrEmpty("Email"),
            DisplayName = reader.GetStringOrEmpty("DisplayName"),
            Signature = reader.GetStringOrEmpty("Signature"),
            IncomingProtocol = Enum.Parse<MailProtocol>(reader.GetStringOrEmpty("IncomingProtocol")),
            Imap = ReadServer(reader, "Imap"),
            Pop3 = ReadServer(reader, "Pop3"),
            Smtp = ReadServer(reader, "Smtp")
        };
    }

    private static ServerSettings ReadServer(SqliteDataReader reader, string prefix)
    {
        var security = reader.GetStringOrEmpty(prefix + "Security");
        return new ServerSettings
        {
            Host = reader.GetStringOrEmpty(prefix + "Host"),
            Port = reader.GetIntOrZero(prefix + "Port"),
            Security = security == "" ? SecurityMode.SslTls : Enum.Parse<SecurityMode>(security)
        };
    }
}
