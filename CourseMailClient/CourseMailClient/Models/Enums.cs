namespace CourseMailClient.Models;

public enum Importance
{
    Low = 0,
    Normal = 1,
    High = 2
}

public enum MailProtocol
{
    Imap,
    Pop3
}

public enum SecurityMode
{
    SslTls,
    StartTls
}

public enum FolderType
{
    Inbox,
    Sent,
    Drafts,
    Trash,
    Custom
}
