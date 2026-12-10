using CourseMailClient.Data;
using CourseMailClient.Models;

namespace CourseMailClient.Services;

public class MessageOrganizerService : IMessageOrganizerService
{
    private readonly MessageRepository messages;
    private readonly FolderRepository folders;
    private readonly IAttachmentService attachments;

    public MessageOrganizerService(MessageRepository messages, FolderRepository folders, IAttachmentService attachments)
    {
        this.messages = messages;
        this.folders = folders;
        this.attachments = attachments;
    }

    public List<Folder> GetFolders(int accountId) => folders.GetByAccount(accountId);

    public Folder GetFolder(int folderId) => folders.GetById(folderId);

    public Folder CreateFolder(int accountId, string name)
    {
        name = name?.Trim() ?? "";
        if (name == "")
            throw new ArgumentException("Назва папки не може бути порожньою.");
        if (folders.FindByName(accountId, name) != null)
            throw new InvalidOperationException($"Папка «{name}» уже існує.");

        var folder = new Folder { AccountId = accountId, Name = name, Type = FolderType.Custom };
        folder.Id = folders.Insert(folder);
        return folder;
    }

    public List<EmailMessage> GetMessages(int folderId) => messages.GetHeaders(folderId);

    public EmailMessage GetMessage(int messageId) => messages.GetFull(messageId);

    public List<EmailMessage> Search(int accountId, string text) => messages.Search(accountId, text.Trim());

    public void MoveToFolder(int messageId, int folderId) => messages.MoveToFolder(messageId, folderId);

    public void SetCategory(int messageId, string category) => messages.SetCategory(messageId, category?.Trim());

    public void SetImportance(int messageId, Importance importance) => messages.SetImportance(messageId, importance);

    public void SetRead(int messageId, bool isRead) => messages.SetRead(messageId, isRead);

    public void MoveToTrash(EmailMessage message)
    {
        var trash = folders.GetByType(message.AccountId, FolderType.Trash);
        messages.MoveToFolder(message.Id, trash.Id);
    }

    public void DeletePermanently(int messageId)
    {
        var deletedAttachments = messages.Delete(messageId);
        attachments.DeleteFiles(deletedAttachments);
    }

    // Окрема папка з великою кількістю листів для перевірки швидкодії списку
    public Folder CreatePerformanceTestFolder(int accountId, int messageCount)
    {
        const string name = "Тест продуктивності";
        var folder = folders.FindByName(accountId, name) ?? CreateFolder(accountId, name);

        var random = new Random();
        var testMessages = Enumerable.Range(1, messageCount).Select(i => new EmailMessage
        {
            AccountId = accountId,
            FolderId = folder.Id,
            MessageId = $"test-{Guid.NewGuid():N}@local",
            From = $"Тестовий відправник {i % 25} <sender{i % 25}@example.com>",
            To = new List<string> { "me@example.com" },
            Subject = $"Тестовий лист №{i}",
            Body = "Текст тестового листа для перевірки швидкодії.",
            Date = DateTime.Now.AddMinutes(-i * 7),
            IsRead = random.Next(3) != 0,
            Importance = (Importance)random.Next(3)
        });

        messages.SaveMany(testMessages);
        return folder;
    }
}
