using CourseMailClient.Core;
using CourseMailClient.Data;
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

        var bus = new ServiceBus();
        bus.Register<IAccountService>(new AccountService(db, accountRepository, folderRepository));
        bus.Register<IAutoConfigService>(new AutoConfigService());
        bus.Register<IMailReceiveService>(new MailReceiveService(messageRepository, folderRepository));
        bus.Register<IMessageOrganizerService>(new MessageOrganizerService(messageRepository, folderRepository));
        return bus;
    }
}
