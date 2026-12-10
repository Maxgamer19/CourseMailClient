using System.Text.RegularExpressions;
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

    public EmailMessageBuilder SetImportance(Importance importance)
    {
        message.Importance = importance;
        return this;
    }

    public EmailMessageBuilder SetCategory(string category)
    {
        message.Category = category?.Trim() ?? "";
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

    public static EmailMessageBuilder ReplyTo(EmailMessage original, string myAddress)
    {
        var subject = original.Subject.StartsWith("Re:", StringComparison.OrdinalIgnoreCase)
            ? original.Subject
            : "Re: " + original.Subject;

        var originalText = original.IsHtml ? HtmlToText(original.Body) : original.Body;
        var quoted = string.Join(Environment.NewLine,
            originalText.Split('\n').Select(line => "> " + line.TrimEnd('\r')));

        var body = Environment.NewLine + Environment.NewLine +
                   $"{original.Date:dd.MM.yyyy HH:mm}, {original.From} написав(ла):" + Environment.NewLine +
                   quoted;

        return new EmailMessageBuilder()
            .SetFrom(myAddress)
            .AddTo(ExtractAddress(original.From))
            .SetSubject(subject)
            .SetBody(body);
    }

    public static bool IsValidAddress(string address)
    {
        return MailboxAddress.TryParse(address, out var mailbox) &&
               mailbox.Address.Contains('@') &&
               !mailbox.Address.EndsWith("@");
    }

    private static string ExtractAddress(string from)
    {
        return MailboxAddress.TryParse(from, out var mailbox) ? mailbox.Address : from;
    }

    private static string HtmlToText(string html)
    {
        var text = Regex.Replace(html, @"<(style|script|head)[^>]*>.*?</\1>", "",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        text = Regex.Replace(text, @"<(br|/p|/div|/tr|/h\d)[^>]*>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, "<[^>]+>", "");
        text = System.Net.WebUtility.HtmlDecode(text);
        text = Regex.Replace(text, @"[ \t]*\n\s*\n\s*", "\n\n");
        return text.Trim();
    }
}
