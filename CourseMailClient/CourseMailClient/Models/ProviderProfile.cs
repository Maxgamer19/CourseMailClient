namespace CourseMailClient.Models;

public class ProviderProfile
{
    public string Name { get; set; } = "";
    public string[] Domains { get; set; } = Array.Empty<string>();
    public ServerSettings Imap { get; set; }
    public ServerSettings Pop3 { get; set; }
    public ServerSettings Smtp { get; set; }
    public string Note { get; set; } = "";

    public List<MailProtocol> SupportedProtocols
    {
        get
        {
            var result = new List<MailProtocol>();
            if (Imap != null) result.Add(MailProtocol.Imap);
            if (Pop3 != null) result.Add(MailProtocol.Pop3);
            return result;
        }
    }
}
