using CourseMailClient.Data;
using CourseMailClient.Mail.Receiving;
using CourseMailClient.Models;

namespace CourseMailClient.Services;

public class MailReceiveService : IMailReceiveService
{
    private readonly MessageRepository messages;
    private readonly FolderRepository folders;

    public MailReceiveService(MessageRepository messages, FolderRepository folders)
    {
        this.messages = messages;
        this.folders = folders;
    }

    public Task<int> FetchAsync(Account account, string password)
    {
        return CreateReceiver(account).FetchMessagesAsync(account, password);
    }

    private MailReceiver CreateReceiver(Account account)
    {
        if (account.IncomingProtocol != MailProtocol.Imap)
            throw new InvalidOperationException("Отримання через POP3 поки не підтримується.");
        if (account.Imap.IsEmpty)
            throw new InvalidOperationException("Для облікового запису не налаштовано IMAP-сервер.");

        return new ImapMailReceiver(messages, folders);
    }
}
