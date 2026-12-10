using CourseMailClient.Models;
using MimeKit;

namespace CourseMailClient.Services;

public interface IAttachmentService
{
    AttachmentInfo AddAttachment(string sourcePath);
    AttachmentInfo SaveIncoming(MimePart part);
    string SaveToDisk(AttachmentInfo attachment, string targetDirectory);
    void DeleteFiles(IEnumerable<AttachmentInfo> attachments);
}
