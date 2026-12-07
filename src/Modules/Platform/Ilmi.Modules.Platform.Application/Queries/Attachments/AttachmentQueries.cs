using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Application.Common;
using Ilmi.Modules.Platform.Contracts.Dtos;
using Ilmi.Modules.Platform.Contracts.Services;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Application.Queries.Attachments;

/// <summary>
/// The details of one attachment the caller uploaded. Requires a session. Another user's attachment, a guest upload, a deleted or an
/// unknown id all answer the same not-found error, so the endpoint never reveals that a file exists.
/// </summary>
public sealed record GetMyAttachmentQuery(Guid Id) : IQuery<AttachmentDto>;

public sealed class GetMyAttachmentHandler(ICurrentUser current, IAttachmentDirectory attachments) : IQueryHandler<GetMyAttachmentQuery, AttachmentDto>
{
    public async Task<Result<AttachmentDto>> HandleAsync(GetMyAttachmentQuery q, CancellationToken ct)
    {
        if (current.UserId is not { } userId) return PlatformApplicationErrors.Unauthenticated;
        var attachment = await attachments.GetAsync(q.Id, ct);
        if (attachment is null || attachment.UploadedByUserId != userId) return PlatformApplicationErrors.AttachmentNotFound;
        return attachment;
    }
}
