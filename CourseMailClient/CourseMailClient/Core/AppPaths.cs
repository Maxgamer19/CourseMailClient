namespace CourseMailClient.Core;

public static class AppPaths
{
    public static string DataDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CourseMailClient");

    public static string DatabaseFile => Path.Combine(DataDir, "mailclient.db");
    public static string AttachmentsDir => Path.Combine(DataDir, "Attachments");
    public static string SendLogFile => Path.Combine(DataDir, "logs", "send.log");
}
