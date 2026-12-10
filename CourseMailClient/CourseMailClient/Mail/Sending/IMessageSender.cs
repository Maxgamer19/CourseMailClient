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

public class AttachmentLimitException : SendException
{
    public AttachmentLimitException(long totalSize, long limit)
        : base($"Розмір вкладень {AttachmentInfo.FormatSize(totalSize)} перевищує ліміт {AttachmentInfo.FormatSize(limit)}. " +
               "Видаліть частину файлів.")
    {
    }
}
