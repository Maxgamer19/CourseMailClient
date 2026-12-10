using CourseMailClient.Models;
using MailKit.Security;
using MimeKit;

namespace CourseMailClient.Mail;

public static class MimeConverter
{
    public static EmailMessage FromMime(MimeMessage mime)
    {
        var message = new EmailMessage
        {
            MessageId = mime.MessageId ?? "",
            From = mime.From.Mailboxes.FirstOrDefault()?.ToString() ?? "",
            To = mime.To.Mailboxes.Select(m => m.Address).ToList(),
            Cc = mime.Cc.Mailboxes.Select(m => m.Address).ToList(),
            Subject = mime.Subject ?? "",
            Date = mime.Date == DateTimeOffset.MinValue ? DateTime.Now : mime.Date.LocalDateTime
        };

        if (mime.HtmlBody != null)
        {
            message.Body = mime.HtmlBody;
            message.IsHtml = true;
        }
        else
        {
            message.Body = mime.TextBody ?? "";
        }

        return message;
    }

    public static SecureSocketOptions ToSocketOptions(this SecurityMode security)
    {
        return security == SecurityMode.StartTls
            ? SecureSocketOptions.StartTls
            : SecureSocketOptions.SslOnConnect;
    }
}
