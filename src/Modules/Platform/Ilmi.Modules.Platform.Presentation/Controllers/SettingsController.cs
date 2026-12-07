using Ilmi.Modules.Platform.Application.Commands.Settings;
using Ilmi.Modules.Platform.Application.Dtos;
using Ilmi.Modules.Platform.Application.Queries.Settings;
using Ilmi.Modules.Platform.Presentation.Requests;
using Ilmi.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ilmi.Modules.Platform.Presentation.Controllers;

/// <summary>System settings (platform.system_settings).</summary>
[ApiController]
[Route("api/settings")]
[Produces("application/json")]
public sealed class SettingsController : ControllerBase
{
    /// <summary>Every setting with its value, type, description and last change time, ordered by key. Public.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SettingDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSettings(
        [FromServices] IQueryHandler<GetSettingsQuery, IReadOnlyList<SettingDto>> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetSettingsQuery(), ct)).ToActionResult(this);

    /// <summary>
    /// Changes the value of an existing setting; any signed-in user may call it. The value must fit the setting's type
    /// (Int: whole number &gt;= 0; Duration: whole number &gt;= 1; Bool: true/false; String: 1-500 characters).
    /// </summary>
    [HttpPut("{key}")]
    [Authorize(AuthenticationSchemes = PlatformAuthentication.SessionScheme)]
    [ProducesResponseType<SettingDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeSetting(string key, [FromBody] ChangeSettingRequest body,
        [FromServices] ICommandHandler<ChangeSettingCommand, SettingDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new ChangeSettingCommand(key, body.Value), ct)).ToActionResult(this);
}
