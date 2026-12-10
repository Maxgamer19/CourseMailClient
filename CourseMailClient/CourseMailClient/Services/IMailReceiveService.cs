using CourseMailClient.Models;

namespace CourseMailClient.Services;

public interface IMailReceiveService
{
    // Повертає кількість нових листів
    Task<int> FetchAsync(Account account, string password);
}
