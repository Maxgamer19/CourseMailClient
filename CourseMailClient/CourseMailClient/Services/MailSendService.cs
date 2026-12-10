using CourseMailClient.Mail.Sending;
using CourseMailClient.Models;

namespace CourseMailClient.Services;

public class MailSendService : IMailSendService
{
    private readonly IMessageSender sender;

    // sender — це вже зібраний ланцюжок декораторів (див. CompositionRoot)
    public MailSendService(IMessageSender sender)
    {
        this.sender = sender;
    }

    public Task SendAsync(EmailMessage message, Account account, string password)
    {
        message.AccountId = account.Id;
        return sender.SendAsync(message, account, password);
    }
}
