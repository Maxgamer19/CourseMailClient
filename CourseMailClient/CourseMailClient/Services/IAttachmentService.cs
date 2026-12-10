using CourseMailClient.Models;
using MimeKit;

namespace CourseMailClient.Services;

public interface IAttachmentService
{
    AttachmentInfo SaveIncoming(MimePart part);
    string SaveToDisk(AttachmentInfo attachment, string targetDirectory);
}
