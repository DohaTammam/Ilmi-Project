using Ilmi.Modules.Platform.Application.Commands.Attachments;
using Ilmi.Modules.Platform.Application.Queries.Attachments;
using Ilmi.Modules.Platform.Contracts.Dtos;
using Ilmi.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ilmi.Modules.Platform.Presentation.Controllers;

/// <summary>The shared file catalogue (platform.attachments). Files go to object storage; until one is configured, uploads answer 503.</summary>
[ApiController]
[Route("api/attachments")]
[Produces("application/json")]
public sealed class AttachmentsController : ControllerBase
{
    /// <summary>A request a little above the 3 MB file limit, so an oversized file gets a clear error instead of a cut connection.</summary>
    private const long MaxRequestBytes = 4 * 1024 * 1024;

    /// <summary>
    /// Uploads one file (multipart/form-data, field <c>file</c>). Public: guests may upload; a valid session records the uploader.
    /// Allowed: jpg, jpeg, png, pdf, pptx, doc, docx, up to 3 MB.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [Authorize(AuthenticationSchemes = PlatformAuthentication.SessionScheme)]
    [AllowAnonymous]
    [ProducesResponseType<AttachmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Upload(IFormFile file,
        [FromServices] ICommandHandler<UploadAttachmentCommand, AttachmentDto> handler, CancellationToken ct)
    {
        await using var content = file.OpenReadStream();
        return (await handler.HandleAsync(new UploadAttachmentCommand(content, file.FileName, file.ContentType, file.Length), ct)).ToCreated(this);
    }

    /// <summary>The details of an attachment the caller uploaded. Anything else (another user's, a guest's, deleted, unknown) is 404.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(AuthenticationSchemes = PlatformAuthentication.SessionScheme)]
    [ProducesResponseType<AttachmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttachment(Guid id,
        [FromServices] IQueryHandler<GetMyAttachmentQuery, AttachmentDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetMyAttachmentQuery(id), ct)).ToActionResult(this);
}
