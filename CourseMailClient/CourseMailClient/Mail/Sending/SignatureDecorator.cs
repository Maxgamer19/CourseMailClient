using System.Net;
using CourseMailClient.Models;

namespace CourseMailClient.Mail.Sending;

public class SignatureDecorator : SenderDecorator
{
    public SignatureDecorator(IMessageSender inner) : base(inner) { }

    public override Task SendAsync(EmailMessage message, Account account, string password)
    {
        var signature = account.Signature?.Trim();
        if (!string.IsNullOrEmpty(signature))
        {
            message.Body += message.IsHtml
                ? "<br><br>-- <br>" + WebUtility.HtmlEncode(signature).Replace("\n", "<br>")
                : Environment.NewLine + Environment.NewLine + "-- " + Environment.NewLine + signature;
        }

        return base.SendAsync(message, account, password);
    }
}
