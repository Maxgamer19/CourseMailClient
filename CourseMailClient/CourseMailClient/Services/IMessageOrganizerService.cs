using CourseMailClient.Models;

namespace CourseMailClient.Services;

public interface IMessageOrganizerService
{
    List<Folder> GetFolders(int accountId);

    List<EmailMessage> GetMessages(int folderId);
    EmailMessage GetMessage(int messageId);
    void SetRead(int messageId, bool isRead);
}
