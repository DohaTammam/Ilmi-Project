namespace Ilmi.Modules.Platform.Application;

/// <summary>
/// Rules of the generic upload endpoint (POST /api/attachments). The defaults are the project's file rules (G11): the allowed types
/// jpg, jpeg, png, pdf, pptx, doc, docx and 3 MB per file. A module that uploads through IAttachmentDirectory applies its own rules.
/// </summary>
public sealed class AttachmentUploadOptions
{
    public IReadOnlyList<string> AllowedExtensions { get; set; } = ["jpg", "jpeg", "png", "pdf", "pptx", "doc", "docx"];
    public long MaxSizeBytes { get; set; } = 3 * 1024 * 1024;
}
