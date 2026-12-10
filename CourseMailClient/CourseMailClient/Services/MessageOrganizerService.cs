using CourseMailClient.Data;
using CourseMailClient.Models;

namespace CourseMailClient.Services;

public class MessageOrganizerService : IMessageOrganizerService
{
    private readonly FolderRepository folders;

    public MessageOrganizerService(FolderRepository folders)
    {
        this.folders = folders;
    }

    public List<Folder> GetFolders(int accountId) => folders.GetByAccount(accountId);
}
