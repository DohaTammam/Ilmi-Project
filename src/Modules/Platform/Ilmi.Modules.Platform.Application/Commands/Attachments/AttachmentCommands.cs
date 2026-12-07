using FluentValidation;
using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Application.Common;
using Ilmi.Modules.Platform.Contracts.Dtos;
using Ilmi.Modules.Platform.Contracts.Services;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Application.Commands.Attachments;

/// <summary>
/// Uploads one file through the generic endpoint. Guests may upload (Contact Us allows guests); a signed-in uploader is recorded.
/// The controller builds this command from the multipart form; <paramref name="Length"/> is the size of the file actually received.
/// </summary>
public sealed record UploadAttachmentCommand(Stream Content, string FileName, string ContentType, long Length) : ICommand<AttachmentDto>
{
    // The default record ToString would print the stream object; only the metadata is useful in logs.
    public override string ToString() => $"UploadAttachmentCommand {{ FileName = {FileName}, ContentType = {ContentType}, Length = {Length} }}";
}

public sealed class UploadAttachmentValidator : AbstractValidator<UploadAttachmentCommand>
{
    public UploadAttachmentValidator()
    {
        RuleFor(x => x.FileName).NotEmpty().WithMessage("A file is required.");
        RuleFor(x => x.Length).GreaterThan(0).WithMessage("The file is empty.");
    }
}

public sealed class UploadAttachmentHandler(
    IValidator<UploadAttachmentCommand> validator, ICurrentUser current, IAttachmentDirectory attachments, AttachmentUploadOptions options)
    : ICommandHandler<UploadAttachmentCommand, AttachmentDto>
{
    public async Task<Result<AttachmentDto>> HandleAsync(UploadAttachmentCommand c, CancellationToken ct)
    {
        if (await validator.CheckAsync(c, ct) is { } invalid) return invalid;
        var extension = Path.GetExtension(c.FileName).TrimStart('.').ToLowerInvariant();
        if (!options.AllowedExtensions.Contains(extension)) return PlatformApplicationErrors.AttachmentTypeNotAllowed;
        if (c.Length > options.MaxSizeBytes) return PlatformApplicationErrors.AttachmentTooLarge;

        var result = await attachments.UploadAsync(new AttachmentUploadDto(c.Content, c.FileName, c.ContentType, current.UserId), ct);
        return result.Outcome switch
        {
            AttachmentUploadOutcome.Stored => result.Attachment!,
            AttachmentUploadOutcome.StorageNotConfigured => throw new ExternalIntegrationException("FileStorage", result.ErrorMessage ?? "No file storage is configured."),
            _ => Error.Validation(result.ErrorCode ?? "attachment.invalid", result.ErrorMessage ?? "The file is not valid.")
        };
    }
}
