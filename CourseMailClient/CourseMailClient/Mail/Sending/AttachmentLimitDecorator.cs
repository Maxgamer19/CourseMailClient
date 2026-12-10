using CourseMailClient.Models;

namespace CourseMailClient.Mail.Sending;

public class AttachmentLimitDecorator : SenderDecorator
{
    private readonly long maxTotalSize;

    public AttachmentLimitDecorator(IMessageSender inner, long maxTotalSize) : base(inner)
    {
        this.maxTotalSize = maxTotalSize;
    }

    public override Task SendAsync(EmailMessage message, Account account, string password)
    {
        long totalSize = message.Attachments.Sum(a => a.Size);
        if (totalSize > maxTotalSize)
            throw new AttachmentLimitException(totalSize, maxTotalSize);

        return base.SendAsync(message, account, password);
    }
}
