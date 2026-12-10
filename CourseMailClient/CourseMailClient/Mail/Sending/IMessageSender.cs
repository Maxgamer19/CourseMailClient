using CourseMailClient.Models;

namespace CourseMailClient.Mail.Sending;

public interface IMessageSender
{
    Task SendAsync(EmailMessage message, Account account, string password);
}

public class SendException : Exception
{
    public SendException(string message, Exception inner = null) : base(message, inner) { }
}
