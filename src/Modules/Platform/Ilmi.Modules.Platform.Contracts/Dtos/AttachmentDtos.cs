namespace Ilmi.Modules.Platform.Contracts.Dtos;

/// <summary>A file of the shared catalogue (platform.attachments) as other modules see it.</summary>
/// <param name="FileExtension">Lower case, without the dot.</param>
/// <param name="Sha256">Lower-case hex of the content hash, or null when none was recorded.</param>
public sealed record AttachmentDto(
    Guid Id, string OriginalFileName, string FileExtension, string ContentType, long SizeBytes, string? Sha256,
    Guid? UploadedByUserId, DateTime UploadedAt);

/// <summary>
/// A file to store. The owning module checks its own rules (allowed extensions, maximum size, count) before uploading; the
/// catalogue only requires a file name with an extension, a content type and a non-empty content.
/// </summary>
/// <param name="UploadedByUserId">The signed-in user, or null for a guest or the system.</param>
public sealed record AttachmentUploadDto(Stream Content, string FileName, string ContentType, Guid? UploadedByUserId);

public enum AttachmentUploadOutcome
{
    /// <summary>The file is in storage and registered.</summary>
    Stored,
    /// <summary>The upload broke a catalogue rule; nothing was stored. See ErrorCode.</summary>
    Invalid,
    /// <summary>No file storage is configured yet; nothing was stored. Callers answer HTTP 503.</summary>
    StorageNotConfigured
}

/// <param name="Attachment">Set when <paramref name="Outcome"/> is Stored.</param>
/// <param name="ErrorCode">Stable code (for example <c>attachment.empty</c>, <c>integration.not_configured</c>) when not Stored.</param>
public sealed record AttachmentUploadResultDto(AttachmentUploadOutcome Outcome, AttachmentDto? Attachment, string? ErrorCode, string? ErrorMessage);
