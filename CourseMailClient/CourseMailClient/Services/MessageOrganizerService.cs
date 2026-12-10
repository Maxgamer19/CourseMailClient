using CourseMailClient.Data;
using CourseMailClient.Models;

namespace CourseMailClient.Services;

public class MessageOrganizerService : IMessageOrganizerService
{
    private readonly MessageRepository messages;
    private readonly FolderRepository folders;

    public MessageOrganizerService(MessageRepository messages, FolderRepository folders)
    {
        this.messages = messages;
        this.folders = folders;
    }

    public List<Folder> GetFolders(int accountId) => folders.GetByAccount(accountId);

    public List<EmailMessage> GetMessages(int folderId) => messages.GetHeaders(folderId);

    public EmailMessage GetMessage(int messageId) => messages.GetFull(messageId);

    public void SetRead(int messageId, bool isRead) => messages.SetRead(messageId, isRead);
}
