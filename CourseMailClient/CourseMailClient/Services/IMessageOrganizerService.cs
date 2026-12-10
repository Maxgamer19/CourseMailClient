using CourseMailClient.Models;

namespace CourseMailClient.Services;

public interface IMessageOrganizerService
{
    List<Folder> GetFolders(int accountId);
    Folder GetFolder(int folderId);
    Folder CreateFolder(int accountId, string name);

    List<EmailMessage> GetMessages(int folderId);
    EmailMessage GetMessage(int messageId);
    List<EmailMessage> Search(int accountId, string text);

    void MoveToFolder(int messageId, int folderId);
    void SetCategory(int messageId, string category);
    void SetImportance(int messageId, Importance importance);
    void SetRead(int messageId, bool isRead);

    void MoveToTrash(EmailMessage message);
    void DeletePermanently(int messageId);

    Folder CreatePerformanceTestFolder(int accountId, int messageCount);
}
