namespace CourseMailClient.Models;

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
