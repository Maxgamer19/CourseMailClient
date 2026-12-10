using CourseMailClient.Models;
using MailKit.Net.Smtp;

namespace CourseMailClient.Mail.Sending;

public class SmtpMessageSender : IMessageSender
{
    public async Task SendAsync(EmailMessage message, Account account, string password)
    {
        if (account.Smtp.IsEmpty)
            throw new SendException("Для облікового запису не вказано SMTP-сервер.");

        var mime = MimeConverter.ToMime(message, account);

        using var client = new SmtpClient();
        try
        {
            await client.ConnectAsync(account.Smtp.Host, account.Smtp.Port, account.Smtp.Security.ToSocketOptions());
            await client.AuthenticateAsync(account.Email, password);
            await client.SendAsync(mime);
            await client.DisconnectAsync(true);
        }
        catch (Exception ex)
        {
            throw new SendException("Сервер не прийняв лист: " + ex.Message, ex);
        }

        message.MessageId = mime.MessageId;
        message.From = account.Email;
        message.Date = DateTime.Now;
    }
}
