using CourseMailClient.Models;

namespace CourseMailClient.Mail.Sending;

public class DefaultSubjectDecorator : SenderDecorator
{
    public const string DefaultSubject = "(без теми)";

    public DefaultSubjectDecorator(IMessageSender inner) : base(inner) { }

    public override Task SendAsync(EmailMessage message, Account account, string password)
    {
        if (string.IsNullOrWhiteSpace(message.Subject))
            message.Subject = DefaultSubject;

        return base.SendAsync(message, account, password);
    }
}
