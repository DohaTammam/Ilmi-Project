using Ilmi.Modules.Family.Application.Commands.Dependents;
using Ilmi.Modules.Family.Application.Dtos;
using Ilmi.Modules.Family.Application.Queries.Family;
using Ilmi.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ilmi.Modules.Family.Presentation.Controllers;

/// <summary>Manage family. Every action needs a session; adding a dependent needs a Parent or an Adult (403 otherwise).</summary>
[ApiController]
[Route("api/family")]
[Produces("application/json")]
[Authorize(AuthenticationSchemes = FamilyAuthentication.SessionScheme)]
public sealed class FamilyController : ControllerBase
{
    /// <summary>The caller's dependents (active links), oldest first. QR codes are never included (BR04).</summary>
    [HttpGet]
    [ProducesResponseType<FamilyDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFamily([FromServices] IQueryHandler<GetMyFamilyQuery, FamilyDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetMyFamilyQuery(), ct)).ToActionResult(this);

    /// <summary>
    /// Add Dependent (UC013) steps 3-4: the dependent's details (same fields as self-registration; Child or Teen only; the mobile may be
    /// shared, BR05). A one-time code is emailed to the dependent's address.
    /// </summary>
    [HttpPost("dependents")]
    [ProducesResponseType<AddDependentCodeSentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> RequestAddDependent([FromBody] RequestAddDependentCommand command,
        [FromServices] ICommandHandler<RequestAddDependentCommand, AddDependentCodeSentDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(command, ct)).ToActionResult(this);

    /// <summary>
    /// Add Dependent steps 5-9: the code the dependent received. Creates the account (active, password emailed: MSG003), links it,
    /// makes the caller a Parent and returns INF006 with the updated family. 201.
    /// </summary>
    [HttpPost("dependents/verify")]
    [ProducesResponseType<DependentAddedDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> VerifyAddDependent([FromBody] VerifyAddDependentCommand command,
        [FromServices] ICommandHandler<VerifyAddDependentCommand, DependentAddedDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(command, ct)).ToCreated(this);
}
