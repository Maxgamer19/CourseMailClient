namespace CourseMailClient.Models;

public class Account
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Signature { get; set; } = "";
    public MailProtocol IncomingProtocol { get; set; } = MailProtocol.Imap;

    public ServerSettings Imap { get; set; } = new();
    public ServerSettings Pop3 { get; set; } = new();
    public ServerSettings Smtp { get; set; } = new();

    public override string ToString() => Email;
}

public class ServerSettings
{
    public string Host { get; set; } = "";
    public int Port { get; set; }
    public SecurityMode Security { get; set; } = SecurityMode.SslTls;

    public bool IsEmpty => string.IsNullOrWhiteSpace(Host);

    public ServerSettings() { }

    public ServerSettings(string host, int port, SecurityMode security)
    {
        Host = host;
        Port = port;
        Security = security;
    }
}
