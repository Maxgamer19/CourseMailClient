using CourseMailClient.Models;
using MimeKit;

namespace CourseMailClient.Services;

public class AttachmentService : IAttachmentService
{
    public const long MaxTotalSize = 25L * 1024 * 1024;

    private static readonly char[] ForbiddenChars =
        Path.GetInvalidFileNameChars().Concat(new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' }).Distinct().ToArray();

    private readonly string storageRoot;

    public AttachmentService(string storageRoot)
    {
        this.storageRoot = Path.GetFullPath(storageRoot);
        Directory.CreateDirectory(this.storageRoot);
    }

    public AttachmentInfo AddAttachment(string sourcePath)
    {
        var file = new FileInfo(sourcePath);
        if (!file.Exists)
            throw new FileNotFoundException("Файл не знайдено", sourcePath);
        if (file.Length > MaxTotalSize)
            throw new InvalidOperationException(
                $"Файл {file.Name} більший за {AttachmentInfo.FormatSize(MaxTotalSize)}.");

        var targetPath = CreateStoragePath(file.Name);
        File.Copy(file.FullName, targetPath);

        return new AttachmentInfo
        {
            FileName = Path.GetFileName(targetPath),
            ContentType = MimeTypes.GetMimeType(targetPath),
            Size = file.Length,
            FilePath = targetPath
        };
    }

    public AttachmentInfo SaveIncoming(MimePart part)
    {
        var targetPath = CreateStoragePath(part.FileName);

        // Вкладення одразу пишеться у файл, а не тримається цілим у пам'яті
        using (var stream = File.Create(targetPath))
            part.Content.DecodeTo(stream);

        return new AttachmentInfo
        {
            FileName = Path.GetFileName(targetPath),
            ContentType = part.ContentType.MimeType,
            Size = new FileInfo(targetPath).Length,
            FilePath = targetPath
        };
    }

    public string SaveToDisk(AttachmentInfo attachment, string targetDirectory)
    {
        var name = SanitizeFileName(attachment.FileName);
        var targetPath = Path.Combine(targetDirectory, name);

        int copy = 1;
        while (File.Exists(targetPath))
        {
            targetPath = Path.Combine(targetDirectory,
                $"{Path.GetFileNameWithoutExtension(name)} ({copy}){Path.GetExtension(name)}");
            copy++;
        }

        File.Copy(attachment.FilePath, targetPath);
        return targetPath;
    }

    public void DeleteFiles(IEnumerable<AttachmentInfo> attachments)
    {
        foreach (var attachment in attachments)
        {
            if (!File.Exists(attachment.FilePath))
                continue;

            File.Delete(attachment.FilePath);
            var folder = Path.GetDirectoryName(attachment.FilePath);
            if (folder != null && Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
                Directory.Delete(folder);
        }
    }

    // Прибирає з імені шляхи типу "..\..\" та заборонені символи
    public static string SanitizeFileName(string fileName)
    {
        var name = (fileName ?? "").Replace('\\', '/');
        name = name.Substring(name.LastIndexOf('/') + 1);

        foreach (var c in ForbiddenChars)
            name = name.Replace(c, '_');

        name = name.Trim().Trim('.');
        if (name.Length == 0)
            name = "attachment";

        if (name.Length > 120)
        {
            var extension = Path.GetExtension(name);
            name = name[..(120 - extension.Length)] + extension;
        }

        return name;
    }

    private string CreateStoragePath(string originalName)
    {
        var folder = Path.Combine(storageRoot, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);

        var fullPath = Path.GetFullPath(Path.Combine(folder, SanitizeFileName(originalName)));
        if (!fullPath.StartsWith(storageRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Недопустиме ім'я файлу вкладення.");

        return fullPath;
    }
}
