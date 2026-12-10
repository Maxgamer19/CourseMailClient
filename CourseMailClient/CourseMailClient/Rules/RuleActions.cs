using CourseMailClient.Models;

namespace CourseMailClient.Rules;

public interface IFolderLookup
{
    int? FindFolderId(int accountId, string folderName);
}

public interface IRuleAction
{
    // Повертає true, якщо лист було змінено
    bool Apply(EmailMessage message, IFolderLookup folders);
}

public class MoveToFolderAction : IRuleAction
{
    public string FolderName { get; }

    public MoveToFolderAction(string folderName)
    {
        FolderName = folderName;
    }

    public bool Apply(EmailMessage message, IFolderLookup folders)
    {
        var folderId = folders.FindFolderId(message.AccountId, FolderName);
        if (folderId == null || folderId == message.FolderId)
            return false;

        message.FolderId = folderId.Value;
        return true;
    }
}

public class SetCategoryAction : IRuleAction
{
    public string Category { get; }

    public SetCategoryAction(string category)
    {
        Category = category;
    }

    public bool Apply(EmailMessage message, IFolderLookup folders)
    {
        if (message.Category == Category)
            return false;

        message.Category = Category;
        return true;
    }
}

public class SetImportanceAction : IRuleAction
{
    public Importance Importance { get; }

    public SetImportanceAction(Importance importance)
    {
        Importance = importance;
    }

    public bool Apply(EmailMessage message, IFolderLookup folders)
    {
        if (message.Importance == Importance)
            return false;

        message.Importance = Importance;
        return true;
    }
}
