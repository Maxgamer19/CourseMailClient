using CourseMailClient.Data;
using CourseMailClient.Mail.Sending;
using CourseMailClient.Models;

namespace CourseMailClient.Services;

public class MailSendService : IMailSendService
{
    private readonly IMessageSender sender;
    private readonly MessageRepository messages;
    private readonly FolderRepository folders;

    public MailSendService(IMessageSender sender, MessageRepository messages, FolderRepository folders)
    {
        this.sender = sender;
        this.messages = messages;
        this.folders = folders;
    }

    public async Task SendAsync(EmailMessage message, Account account, string password)
    {
        await sender.SendAsync(message, account, password);

        var sentFolder = folders.GetByType(account.Id, FolderType.Sent);
        message.AccountId = account.Id;
        message.FolderId = sentFolder.Id;
        message.IsRead = true;
        messages.Save(message);
    }
}
