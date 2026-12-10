using CourseMailClient.Data;
using CourseMailClient.Models;

namespace CourseMailClient.Services;

public class DraftService : IDraftService
{
    private readonly MessageRepository messages;
    private readonly FolderRepository folders;

    public DraftService(MessageRepository messages, FolderRepository folders)
    {
        this.messages = messages;
        this.folders = folders;
    }

    public int SaveDraft(EmailMessage message, int accountId)
    {
        var drafts = folders.GetByType(accountId, FolderType.Drafts);

        message.AccountId = accountId;
        message.FolderId = drafts.Id;
        message.IsRead = true;
        message.Date = DateTime.Now;

        return messages.Save(message);
    }
}
