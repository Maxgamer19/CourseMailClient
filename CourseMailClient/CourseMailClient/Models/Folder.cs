namespace CourseMailClient.Models;

public class Folder
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public string Name { get; set; } = "";
    public FolderType Type { get; set; } = FolderType.Custom;
    public int UnreadCount { get; set; }

    public bool IsSystem => Type != FolderType.Custom;

    public override string ToString() => Name;
}
