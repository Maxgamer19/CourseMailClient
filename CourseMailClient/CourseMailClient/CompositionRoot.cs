using CourseMailClient.Core;
using CourseMailClient.Data;
using CourseMailClient.Mail.Sending;
using CourseMailClient.Services;

namespace CourseMailClient;

public static class CompositionRoot
{
    public static ServiceBus Build()
    {
        var db = DatabaseManager.Instance;

        var accountRepository = new AccountRepository(db);
        var folderRepository = new FolderRepository(db);
        var messageRepository = new MessageRepository(db);
        var ruleRepository = new RuleRepository(db);

        var attachmentService = new AttachmentService(AppPaths.AttachmentsDir);
        var ruleService = new RuleService(ruleRepository, messageRepository, folderRepository);

        IMessageSender sender = new SmtpMessageSender();
        sender = new SignatureDecorator(sender);
        sender = new AttachmentLimitDecorator(sender, AttachmentService.MaxTotalSize);
        sender = new DefaultSubjectDecorator(sender);
        sender = new SentFolderDecorator(sender, messageRepository, folderRepository);
        sender = new LoggingDecorator(sender, AppPaths.SendLogFile);

        var bus = new ServiceBus();
        bus.Register<IAccountService>(new AccountService(db, accountRepository, folderRepository));
        bus.Register<IAutoConfigService>(new AutoConfigService());
        bus.Register<IMailReceiveService>(new MailReceiveService(messageRepository, folderRepository, ruleService, attachmentService));
        bus.Register<IMailSendService>(new MailSendService(sender));
        bus.Register<IDraftService>(new DraftService(messageRepository, folderRepository));
        bus.Register<IAttachmentService>(attachmentService);
        bus.Register<IMessageOrganizerService>(new MessageOrganizerService(messageRepository, folderRepository, attachmentService));
        bus.Register<IRuleService>(ruleService);
        return bus;
    }
}
