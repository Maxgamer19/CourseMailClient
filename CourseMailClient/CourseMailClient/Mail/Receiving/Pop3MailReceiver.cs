using CourseMailClient.Data;
using CourseMailClient.Models;
using CourseMailClient.Services;
using MailKit.Net.Pop3;
using MimeKit;

namespace CourseMailClient.Mail.Receiving;

public class Pop3MailReceiver : MailReceiver
{
    private readonly Pop3Client client = new();
    private string host = "";

    public Pop3MailReceiver(MessageRepository messages, FolderRepository folders,
        IRuleService rules, IAttachmentService attachments)
        : base(messages, folders, rules, attachments)
    {
    }

    protected override async Task ConnectAsync(Account account)
    {
        host = account.Pop3.Host;
        await client.ConnectAsync(account.Pop3.Host, account.Pop3.Port, account.Pop3.Security.ToSocketOptions());
    }

    protected override async Task AuthenticateAsync(Account account, string password)
    {
        await client.AuthenticateAsync(account.Email, password);
    }

    // POP3 не має папок, тому беремо всю скриньку; Message-ID читаємо з заголовків без завантаження листа
    protected override async Task<List<RemoteMessage>> GetMessageListAsync()
    {
        var result = new List<RemoteMessage>();
        int start = Math.Max(0, client.Count - MaxMessagesPerFetch);

        for (int i = start; i < client.Count; i++)
        {
            var headers = await client.GetMessageHeadersAsync(i);
            var messageId = CleanMessageId(headers[HeaderId.MessageId]);
            if (messageId == "")
                messageId = $"pop3-{i}-{headers[HeaderId.Date]}@{host}";

            result.Add(new RemoteMessage(i, messageId));
        }

        return result;
    }

    protected override async Task<MimeMessage> DownloadMessageAsync(RemoteMessage remote)
    {
        return await client.GetMessageAsync((int)remote.Key);
    }

    protected override async Task DisconnectAsync()
    {
        if (client.IsConnected)
            await client.DisconnectAsync(true);
        client.Dispose();
    }
}
