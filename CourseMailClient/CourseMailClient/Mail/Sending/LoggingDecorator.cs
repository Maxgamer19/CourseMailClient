using CourseMailClient.Models;

namespace CourseMailClient.Mail.Sending;

public class LoggingDecorator : SenderDecorator
{
    private static readonly object fileLock = new();
    private readonly string logFile;

    public LoggingDecorator(IMessageSender inner, string logFile) : base(inner)
    {
        this.logFile = logFile;
    }

    public override async Task SendAsync(EmailMessage message, Account account, string password)
    {
        try
        {
            await base.SendAsync(message, account, password);
            Write("OK", message, account, "");
        }
        catch (Exception ex)
        {
            Write("ERROR", message, account, ex.Message);
            throw;
        }
    }

    private void Write(string status, EmailMessage message, Account account, string details)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {status} | {account.Email} -> " +
                   $"{string.Join(", ", message.To)} | {message.Subject} | вкладень: {message.Attachments.Count}";
        if (details != "")
            line += " | " + details;

        lock (fileLock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(logFile));
            File.AppendAllText(logFile, line + Environment.NewLine);
        }
    }
}
