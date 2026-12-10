using CourseMailClient.Data;
using CourseMailClient.Models;
using CourseMailClient.Services;
using MailKit.Security;
using MimeKit;

namespace CourseMailClient.Mail.Receiving;

public record RemoteMessage(long Key, string MessageId);

public class MailReceiveException : Exception
{
    public MailReceiveException(string message, Exception inner) : base(message, inner) { }
}

public abstract class MailReceiver
{
    protected const int MaxMessagesPerFetch = 200;

    private readonly MessageRepository messages;
    private readonly FolderRepository folders;
    private readonly IRuleService rules;
    private readonly IAttachmentService attachments;

    protected MailReceiver(MessageRepository messages, FolderRepository folders,
        IRuleService rules, IAttachmentService attachments)
    {
        this.messages = messages;
        this.folders = folders;
        this.rules = rules;
        this.attachments = attachments;
    }

    // Шаблонний метод: порядок кроків однаковий для IMAP і POP3
    public async Task<int> FetchMessagesAsync(Account account, string password)
    {
        var inbox = folders.GetByType(account.Id, FolderType.Inbox);
        int newCount = 0;

        try
        {
            await ConnectAsync(account);
            await AuthenticateAsync(account, password);

            var remoteMessages = await GetMessageListAsync();
            foreach (var remote in remoteMessages.TakeLast(MaxMessagesPerFetch))
            {
                if (messages.ExistsByMessageId(account.Id, remote.MessageId))
                    continue;

                var mime = await DownloadMessageAsync(remote);
                SaveMessage(account, inbox, mime, remote.MessageId);
                newCount++;
            }
        }
        catch (AuthenticationException ex)
        {
            throw new MailReceiveException(
                "Сервер відхилив логін або пароль. Для Gmail потрібен пароль застосунку.", ex);
        }
        catch (Exception ex) when (ex is System.Net.Sockets.SocketException || ex is IOException)
        {
            throw new MailReceiveException("Не вдалося з'єднатися з сервером: " + ex.Message, ex);
        }
        finally
        {
            await DisconnectAsync();
        }

        return newCount;
    }

    protected abstract Task ConnectAsync(Account account);
    protected abstract Task AuthenticateAsync(Account account, string password);
    protected abstract Task<List<RemoteMessage>> GetMessageListAsync();
    protected abstract Task<MimeMessage> DownloadMessageAsync(RemoteMessage remote);
    protected abstract Task DisconnectAsync();

    private void SaveMessage(Account account, Folder inbox, MimeMessage mime, string messageId)
    {
        var message = MimeConverter.FromMime(mime, attachments);
        message.AccountId = account.Id;
        message.FolderId = inbox.Id;
        message.MessageId = messageId;

        rules.ApplyRules(message);
        messages.Save(message);
    }

    protected static string CleanMessageId(string value)
    {
        return (value ?? "").Trim().Trim('<', '>');
    }
}
