using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Domain.Entities;

/// <summary>
/// platform.attachments (design revision 3): one row per uploaded file, for any module. The file itself is in object storage; this row
/// holds its metadata. A module attaches files through its own link table, never through an entity_type / entity_id pair. Which
/// extensions and sizes are allowed is each module's rule, not this entity's. The row is written once; the only later change is the
/// soft delete (a clean-up job removes the stored file later).
/// </summary>
public sealed class Attachment
{
    public const int MaxFileNameLength = 255;
    public const int MaxExtensionLength = 10;
    public const int MaxContentTypeLength = 150;

    private Attachment() { }

    /// <summary>
    /// Registers an uploaded file. Only the file name part of <paramref name="originalFileName"/> is kept (no client path). The stored
    /// name is generated (id + extension), so the user's name is never used as a storage path.
    /// </summary>
    public static Result<Attachment> Register(string? originalFileName, string? contentType, long sizeBytes, byte[]? sha256,
        Guid? uploadedBy, DateTime now)
    {
        var name = Path.GetFileName((originalFileName ?? "").Replace('\\', '/')).Trim();
        if (name.Length == 0 || name.Length > MaxFileNameLength) return PlatformErrors.AttachmentFileNameInvalid;
        var extension = Path.GetExtension(name).TrimStart('.').ToLowerInvariant();
        if (extension.Length is 0 or > MaxExtensionLength || !extension.All(char.IsAsciiLetterOrDigit)) return PlatformErrors.AttachmentExtensionInvalid;
        var type = (contentType ?? "").Trim();
        if (type.Length is 0 or > MaxContentTypeLength || !type.All(c => c is > ' ' and <= '~')) return PlatformErrors.AttachmentContentTypeInvalid;
        if (sizeBytes <= 0) return PlatformErrors.AttachmentEmpty;
        if (sha256 is not null && sha256.Length != 32) return PlatformErrors.AttachmentHashInvalid;

        var id = SequentialGuid.Create();
        var storedFileName = $"{id:N}.{extension}";
        return new Attachment
        {
            Id = id, OriginalFileName = name, StoredFileName = storedFileName, FileExtension = extension, ContentType = type,
            SizeBytes = sizeBytes, StoragePath = $"attachments/{storedFileName}", Sha256 = sha256, UploadedBy = uploadedBy, UploadedAt = now
        };
    }

    public Guid Id { get; private set; }
    /// <summary>The name as uploaded. Display and download only; never used as a path.</summary>
    public string OriginalFileName { get; private set; } = "";
    /// <summary>The generated name in storage: id (32 hex digits) + extension.</summary>
    public string StoredFileName { get; private set; } = "";
    /// <summary>Lower case, without the dot (for example <c>pdf</c>).</summary>
    public string FileExtension { get; private set; } = "";
    public string ContentType { get; private set; } = "";
    public long SizeBytes { get; private set; }
    /// <summary>Location in object storage. Unique.</summary>
    public string StoragePath { get; private set; } = "";
    /// <summary>Optional SHA-256 of the content (integrity checks, duplicate detection).</summary>
    public byte[]? Sha256 { get; private set; }
    /// <summary>Logical reference to users.users.id (no foreign key across modules). Null for a guest or the system.</summary>
    public Guid? UploadedBy { get; private set; }
    public DateTime UploadedAt { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    /// <summary>Logical reference to users.users.id. Null when the system deleted it.</summary>
    public Guid? DeletedBy { get; private set; }

    /// <summary>Soft delete. Idempotent: deleting a deleted attachment keeps the original time and actor.</summary>
    public void SoftDelete(Guid? deletedBy, DateTime now)
    {
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedAt = now;
        DeletedBy = deletedBy;
    }
}
