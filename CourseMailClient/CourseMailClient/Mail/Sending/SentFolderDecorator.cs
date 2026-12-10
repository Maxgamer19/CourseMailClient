using CourseMailClient.Data;
using CourseMailClient.Models;

namespace CourseMailClient.Mail.Sending;

public class SentFolderDecorator : SenderDecorator
{
    private readonly MessageRepository messages;
    private readonly FolderRepository folders;

    public SentFolderDecorator(IMessageSender inner, MessageRepository messages, FolderRepository folders)
        : base(inner)
    {
        this.messages = messages;
        this.folders = folders;
    }

    public override async Task SendAsync(EmailMessage message, Account account, string password)
    {
        await base.SendAsync(message, account, password);

        // Сюди доходимо лише після успішної відправки.
        // Якщо це була чернетка (Id уже є), запис просто переїде з «Чернеток» у «Надіслані».
        var sentFolder = folders.GetByType(account.Id, FolderType.Sent);
        message.AccountId = account.Id;
        message.FolderId = sentFolder.Id;
        message.IsRead = true;
        messages.Save(message);
    }
}
