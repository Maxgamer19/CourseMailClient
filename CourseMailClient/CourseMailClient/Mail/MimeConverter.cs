using CourseMailClient.Models;
using CourseMailClient.Services;
using MailKit.Security;
using MimeKit;

namespace CourseMailClient.Mail;

public static class MimeConverter
{
    public static EmailMessage FromMime(MimeMessage mime, IAttachmentService attachments)
    {
        var message = new EmailMessage
        {
            MessageId = mime.MessageId ?? "",
            From = mime.From.Mailboxes.FirstOrDefault()?.ToString() ?? "",
            To = mime.To.Mailboxes.Select(m => m.Address).ToList(),
            Cc = mime.Cc.Mailboxes.Select(m => m.Address).ToList(),
            Subject = mime.Subject ?? "",
            Date = mime.Date == DateTimeOffset.MinValue ? DateTime.Now : mime.Date.LocalDateTime,
            Importance = ReadImportance(mime)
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

        // Беремо і звичайні вкладення, і картинки, вставлені прямо в текст листа (inline)
        foreach (var part in mime.BodyParts.OfType<MimePart>().Where(IsFilePart))
        {
            var attachment = attachments.SaveIncoming(part);
            message.Attachments.Add(attachment);

            // Вбудована картинка в HTML посилається на неї як cid:..., підставляємо шлях до збереженого файлу
            if (message.IsHtml && !string.IsNullOrEmpty(part.ContentId))
                message.Body = message.Body.Replace("cid:" + part.ContentId, new Uri(attachment.FilePath).AbsoluteUri);
        }

        return message;
    }

    public static MimeMessage ToMime(EmailMessage message, Account account)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(account.DisplayName, account.Email));

        foreach (var address in message.To)
            mime.To.Add(MailboxAddress.Parse(address));
        foreach (var address in message.Cc)
            mime.Cc.Add(MailboxAddress.Parse(address));

        mime.Subject = message.Subject;
        mime.Importance = message.Importance switch
        {
            Importance.High => MessageImportance.High,
            Importance.Low => MessageImportance.Low,
            _ => MessageImportance.Normal
        };

        var body = new BodyBuilder();
        if (message.IsHtml)
            body.HtmlBody = message.Body;
        else
            body.TextBody = message.Body;

        foreach (var attachment in message.Attachments)
        {
            using var stream = File.OpenRead(attachment.FilePath);
            body.Attachments.Add(attachment.FileName, stream);
        }

        mime.Body = body.ToMessageBody();
        return mime;
    }

    private static bool IsFilePart(MimePart part)
    {
        if (part.IsAttachment)
            return true;

        return part is not TextPart && !string.IsNullOrEmpty(part.FileName);
    }

    public static SecureSocketOptions ToSocketOptions(this SecurityMode security)
    {
        return security == SecurityMode.StartTls
            ? SecureSocketOptions.StartTls
            : SecureSocketOptions.SslOnConnect;
    }

    private static Importance ReadImportance(MimeMessage mime)
    {
        if (mime.Importance == MessageImportance.High || mime.XPriority <= XMessagePriority.High)
            return Importance.High;
        if (mime.Importance == MessageImportance.Low || mime.XPriority >= XMessagePriority.Low)
            return Importance.Low;
        return Importance.Normal;
    }
}
