namespace CourseMailClient.Models;

public class EmailMessage
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public int FolderId { get; set; }
    public string MessageId { get; set; } = "";

    public string From { get; set; } = "";
    public List<string> To { get; set; } = new();
    public List<string> Cc { get; set; } = new();
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public bool IsHtml { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;

    public bool IsRead { get; set; }
    public Importance Importance { get; set; } = Importance.Normal;
    public string Category { get; set; } = "";

    public List<AttachmentInfo> Attachments { get; set; } = new();

    // Заповнюється, коли зі списку листів читаються лише заголовки без вкладень
    public int AttachmentCount { get; set; }

    public bool HasAttachments => Attachments.Count > 0 || AttachmentCount > 0;
}
