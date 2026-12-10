using CourseMailClient.Models;

namespace CourseMailClient.Mail.Sending;

public abstract class SenderDecorator : IMessageSender
{
    private readonly IMessageSender inner;

    protected SenderDecorator(IMessageSender inner)
    {
        this.inner = inner;
    }

    public virtual Task SendAsync(EmailMessage message, Account account, string password)
    {
        return inner.SendAsync(message, account, password);
    }
}
