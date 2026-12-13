using Ilmi.Modules.Platform.Contracts.Dtos;

namespace Ilmi.Modules.Platform.Contracts.Services;

/// <summary>
/// The shared file catalogue (platform.attachments). A module stores the attachment id in its own link table without a foreign key,
/// so it must call <see cref="GetAsync"/> before it links a file (design revision 3).
/// </summary>
public interface IAttachmentDirectory
{
    /// <summary>The attachment, or null when it does not exist or is soft-deleted.</summary>
    Task<AttachmentDto?> GetAsync(Guid attachmentId, CancellationToken ct = default);

    /// <summary>Stores the file and registers it. The module's own rules (extensions, size, count) must be checked by the caller first.</summary>
    Task<AttachmentUploadResultDto> UploadAsync(AttachmentUploadDto upload, CancellationToken ct = default);

    /// <summary>Soft-deletes the attachment (idempotent). False when it does not exist. The stored file is removed later by a clean-up job.</summary>
    Task<bool> SoftDeleteAsync(Guid attachmentId, Guid? deletedByUserId, CancellationToken ct = default);
}
