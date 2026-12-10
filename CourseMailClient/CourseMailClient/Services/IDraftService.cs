using CourseMailClient.Models;

namespace CourseMailClient.Services;

public interface IDraftService
{
    // Повертає Id чернетки: нової або оновленої
    int SaveDraft(EmailMessage message, int accountId);
}
