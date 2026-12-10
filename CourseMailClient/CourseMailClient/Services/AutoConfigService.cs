using CourseMailClient.Models;

namespace CourseMailClient.Services;

public class AutoConfigService : IAutoConfigService
{
    private static readonly List<ProviderProfile> profiles = new()
    {
        new ProviderProfile
        {
            Name = "Gmail",
            Domains = new[] { "gmail.com", "googlemail.com" },
            Imap = new ServerSettings("imap.gmail.com", 993, SecurityMode.SslTls),
            Pop3 = new ServerSettings("pop.gmail.com", 995, SecurityMode.SslTls),
            Smtp = new ServerSettings("smtp.gmail.com", 465, SecurityMode.SslTls),
            Note = "Gmail приймає лише пароль застосунку (Google-акаунт → Безпека → Паролі застосунків)."
        },
        new ProviderProfile
        {
            Name = "Ukr.net",
            Domains = new[] { "ukr.net" },
            Imap = new ServerSettings("imap.ukr.net", 993, SecurityMode.SslTls),
            Pop3 = new ServerSettings("pop3.ukr.net", 995, SecurityMode.SslTls),
            Smtp = new ServerSettings("smtp.ukr.net", 465, SecurityMode.SslTls),
            Note = "У налаштуваннях скриньки Ukr.net потрібно увімкнути доступ для поштових програм."
        },
        new ProviderProfile
        {
            Name = "I.ua",
            Domains = new[] { "i.ua" },
            Imap = null,
            Pop3 = new ServerSettings("pop.i.ua", 995, SecurityMode.SslTls),
            Smtp = new ServerSettings("smtp.i.ua", 465, SecurityMode.SslTls),
            Note = "I.ua не надає IMAP, пошта отримується лише за POP3. SMTP доступний для VIP-скриньок."
        }
    };

    public ProviderProfile Detect(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        int at = email.LastIndexOf('@');
        if (at < 0 || at == email.Length - 1)
            return null;

        var domain = email[(at + 1)..].Trim().ToLowerInvariant();
        return profiles.FirstOrDefault(p => p.Domains.Contains(domain));
    }
}
