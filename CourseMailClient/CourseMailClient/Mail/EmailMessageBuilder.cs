using CourseMailClient.Models;
using MimeKit;

namespace CourseMailClient.Mail;

public class MessageValidationException : Exception
{
    public MessageValidationException(IEnumerable<string> problems)
        : base(string.Join(Environment.NewLine, problems))
    {
    }
}

public class EmailMessageBuilder
{
    private readonly EmailMessage message = new();

    public EmailMessageBuilder SetFrom(string address)
    {
        message.From = address?.Trim() ?? "";
        return this;
    }

    public EmailMessageBuilder AddTo(string address)
    {
        if (!string.IsNullOrWhiteSpace(address))
            message.To.Add(address.Trim());
        return this;
    }

    public EmailMessageBuilder AddCc(string address)
    {
        if (!string.IsNullOrWhiteSpace(address))
            message.Cc.Add(address.Trim());
        return this;
    }

    public EmailMessageBuilder SetSubject(string subject)
    {
        message.Subject = subject?.Trim() ?? "";
        return this;
    }

    public EmailMessageBuilder SetBody(string body, bool isHtml = false)
    {
        message.Body = body ?? "";
        message.IsHtml = isHtml;
        return this;
    }

    public EmailMessageBuilder AddAttachment(AttachmentInfo attachment)
    {
        message.Attachments.Add(attachment);
        return this;
    }

    public EmailMessage Build()
    {
        var problems = new List<string>();

        if (message.To.Count == 0)
            problems.Add("Вкажіть хоча б одного одержувача.");

        foreach (var address in message.To.Concat(message.Cc))
        {
            if (!IsValidAddress(address))
                problems.Add($"Некоректна адреса: {address}");
        }

        if (string.IsNullOrWhiteSpace(message.Body))
            problems.Add("Текст листа порожній.");

        if (problems.Count > 0)
            throw new MessageValidationException(problems);

        return message;
    }

    // Чернетку можна зберегти без одержувачів і без тексту
    public EmailMessage BuildDraft()
    {
        return message;
    }

    public static bool IsValidAddress(string address)
    {
        return MailboxAddress.TryParse(address, out var mailbox) &&
               mailbox.Address.Contains('@') &&
               !mailbox.Address.EndsWith("@");
    }
}
