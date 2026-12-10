using CourseMailClient.Data;
using CourseMailClient.Mail.Receiving;
using CourseMailClient.Models;

namespace CourseMailClient.Services;

public class MailReceiveService : IMailReceiveService
{
    private readonly MessageRepository messages;
    private readonly FolderRepository folders;
    private readonly IRuleService rules;
    private readonly IAttachmentService attachments;

    public MailReceiveService(MessageRepository messages, FolderRepository folders,
        IRuleService rules, IAttachmentService attachments)
    {
        this.messages = messages;
        this.folders = folders;
        this.rules = rules;
        this.attachments = attachments;
    }

    public Task<int> FetchAsync(Account account, string password)
    {
        return CreateReceiver(account).FetchMessagesAsync(account, password);
    }

    private MailReceiver CreateReceiver(Account account)
    {
        if (account.IncomingProtocol == MailProtocol.Imap)
        {
            if (account.Imap.IsEmpty)
                throw new InvalidOperationException("Для облікового запису не налаштовано IMAP-сервер.");
            return new ImapMailReceiver(messages, folders, rules, attachments);
        }

        if (account.Pop3.IsEmpty)
            throw new InvalidOperationException("Для облікового запису не налаштовано POP3-сервер.");
        return new Pop3MailReceiver(messages, folders, rules, attachments);
    }
}
