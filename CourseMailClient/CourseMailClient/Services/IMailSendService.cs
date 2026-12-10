using CourseMailClient.Models;

namespace CourseMailClient.Services;

public interface IMailSendService
{
    Task SendAsync(EmailMessage message, Account account, string password);
}
