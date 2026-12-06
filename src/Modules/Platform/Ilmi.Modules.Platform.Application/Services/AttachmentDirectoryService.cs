using System.Security.Cryptography;
using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Contracts.Dtos;
using Ilmi.Modules.Platform.Contracts.Services;
using Ilmi.Modules.Platform.Domain.Entities;

namespace Ilmi.Modules.Platform.Application.Services;

/// <summary>
/// Implements the public <see cref="IAttachmentDirectory"/> contract. Upload order: validate, store the file, then register the row,
/// so a failed storage call leaves no row. If the row cannot be saved after the file was stored, the stored file is an orphan that the
/// planned clean-up job must remove (no such job exists yet).
/// </summary>
public sealed class AttachmentDirectoryService(IAttachmentRepository attachments, IFileStorage storage, IUnitOfWork uow, TimeProvider clock)
    : IAttachmentDirectory
{
    public async Task<AttachmentDto?> GetAsync(Guid attachmentId, CancellationToken ct = default)
    {
        var attachment = await attachments.GetAsync(attachmentId, ct);
        return attachment is null || attachment.IsDeleted ? null : ToDto(attachment);
    }

    public async Task<AttachmentUploadResultDto> UploadAsync(AttachmentUploadDto upload, CancellationToken ct = default)
    {
        // The content is buffered to measure and hash it before anything is stored. Module limits are small (Support: 3 MB).
        using var buffer = new MemoryStream();
        await upload.Content.CopyToAsync(buffer, ct);
        var hash = buffer.Length == 0 ? null : SHA256.HashData(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));

        // uploaded_at is datetime2(3): the time is cut to the millisecond so the returned DTO equals what is stored.
        var now = clock.GetUtcNow().UtcDateTime;
        now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMillisecond));
        var registered = Attachment.Register(upload.FileName, upload.ContentType, buffer.Length, hash, upload.UploadedByUserId, now);
        if (registered.IsFailure)
            return new AttachmentUploadResultDto(AttachmentUploadOutcome.Invalid, null, registered.Error!.Code, registered.Error.Message);
        var attachment = registered.Value;

        buffer.Position = 0;
        try { await storage.SaveAsync(attachment.StoragePath, buffer, attachment.ContentType, ct); }
        catch (ExternalIntegrationException e)
        {
            return new AttachmentUploadResultDto(AttachmentUploadOutcome.StorageNotConfigured, null, "integration.not_configured", e.Message);
        }

        attachments.Add(attachment);
        await uow.SaveChangesAsync(ct);
        return new AttachmentUploadResultDto(AttachmentUploadOutcome.Stored, ToDto(attachment), null, null);
    }

    public async Task<bool> SoftDeleteAsync(Guid attachmentId, Guid? deletedByUserId, CancellationToken ct = default)
    {
        var attachment = await attachments.GetAsync(attachmentId, ct);
        if (attachment is null) return false;
        attachment.SoftDelete(deletedByUserId, clock.GetUtcNow().UtcDateTime);
        await uow.SaveChangesAsync(ct);
        return true;
    }

    private static AttachmentDto ToDto(Attachment a) =>
        new(a.Id, a.OriginalFileName, a.FileExtension, a.ContentType, a.SizeBytes,
            a.Sha256 is null ? null : Convert.ToHexStringLower(a.Sha256), a.UploadedBy, a.UploadedAt);
}
