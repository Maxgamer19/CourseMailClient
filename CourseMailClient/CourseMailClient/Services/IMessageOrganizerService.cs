using CourseMailClient.Models;

namespace CourseMailClient.Services;

public interface IMessageOrganizerService
{
    List<Folder> GetFolders(int accountId);
}
