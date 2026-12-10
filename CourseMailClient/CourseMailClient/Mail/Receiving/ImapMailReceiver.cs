using CourseMailClient.Data;
using CourseMailClient.Models;
using CourseMailClient.Services;
using MailKit;
using MailKit.Net.Imap;
using MimeKit;

namespace CourseMailClient.Mail.Receiving;

public class ImapMailReceiver : MailReceiver
{
    private readonly ImapClient client = new();
    private string host = "";

    public ImapMailReceiver(MessageRepository messages, FolderRepository folders,
        IRuleService rules, IAttachmentService attachments)
        : base(messages, folders, rules, attachments)
    {
    }

    protected override async Task ConnectAsync(Account account)
    {
        host = account.Imap.Host;
        await client.ConnectAsync(account.Imap.Host, account.Imap.Port, account.Imap.Security.ToSocketOptions());
    }

    protected override async Task AuthenticateAsync(Account account, string password)
    {
        await client.AuthenticateAsync(account.Email, password);
    }

    protected override async Task<List<RemoteMessage>> GetMessageListAsync()
    {
        await client.Inbox.OpenAsync(FolderAccess.ReadOnly);
        if (client.Inbox.Count == 0)
            return new List<RemoteMessage>();

        var summaries = await client.Inbox.FetchAsync(0, -1,
            MessageSummaryItems.UniqueId | MessageSummaryItems.Envelope);

        return summaries
            .Select(s => new RemoteMessage(
                s.UniqueId.Id,
                string.IsNullOrEmpty(s.Envelope?.MessageId)
                    ? $"imap-{s.UniqueId.Id}@{host}"
                    : CleanMessageId(s.Envelope.MessageId)))
            .ToList();
    }

    protected override async Task<MimeMessage> DownloadMessageAsync(RemoteMessage remote)
    {
        return await client.Inbox.GetMessageAsync(new UniqueId((uint)remote.Key));
    }

    protected override async Task DisconnectAsync()
    {
        if (client.IsConnected)
            await client.DisconnectAsync(true);
        client.Dispose();
    }
}
