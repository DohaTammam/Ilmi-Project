using Ilmi.Modules.Support.Application.Commands.Tickets;
using Ilmi.Modules.Support.Application.Dtos;
using Ilmi.Modules.Support.Application.Queries.Tickets;
using Ilmi.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ilmi.Modules.Support.Presentation.Controllers;

/// <summary>Contact Us (UC019). Open to guests; a signed-in user's ticket also records who sent it.</summary>
[ApiController]
[Route("api/support")]
[Produces("application/json")]
public sealed class SupportController : ControllerBase
{
    /// <summary>The "type of inquiry" options (SRS DDL01). Public.</summary>
    [HttpGet("ticket-types")]
    [ProducesResponseType<IReadOnlyList<TicketTypeDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTicketTypes(
        [FromServices] IQueryHandler<GetTicketTypesQuery, IReadOnlyList<TicketTypeDto>> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetTicketTypesQuery(), ct)).ToActionResult(this);

    /// <summary>The ticket states with their English and Arabic names, in display order. Only <c>Submitted</c> exists in Phase 1. Public.</summary>
    [HttpGet("ticket-statuses")]
    [ProducesResponseType<IReadOnlyList<TicketStatusDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTicketStatuses(
        [FromServices] IQueryHandler<GetTicketStatusesQuery, IReadOnlyList<TicketStatusDto>> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetTicketStatusesQuery(), ct)).ToActionResult(this);

    /// <summary>
    /// Submits a Contact Us ticket and returns its five-digit number. Public: a valid session bearer token, when sent, links the
    /// ticket to that user (the session scheme runs, but [AllowAnonymous] lets guests and invalid tokens through as guests).
    /// </summary>
    [HttpPost("tickets")]
    [Authorize(AuthenticationSchemes = SupportAuthentication.SessionScheme)]
    [AllowAnonymous]
    [ProducesResponseType<TicketSubmittedDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubmitTicket([FromBody] SubmitSupportTicketCommand command,
        [FromServices] ICommandHandler<SubmitSupportTicketCommand, TicketSubmittedDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(command, ct)).ToCreated(this);
}
