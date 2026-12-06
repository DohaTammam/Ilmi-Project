using Ilmi.Modules.Platform.Application.Dtos;
using Ilmi.Modules.Platform.Application.Queries.Lookups;
using Ilmi.SharedKernel.Application;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ilmi.Modules.Platform.Presentation.Controllers;

/// <summary>Public lookups owned by Platform.</summary>
[ApiController]
[Route("api/lookups")]
[Produces("application/json")]
public sealed class CountriesController : ControllerBase
{
    /// <summary>The active countries for a mobile-number field (SRS list DDL03), in display order. Public.</summary>
    [HttpGet("countries")]
    [ProducesResponseType<IReadOnlyList<CountryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCountries(
        [FromServices] IQueryHandler<GetCountriesQuery, IReadOnlyList<CountryDto>> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetCountriesQuery(), ct)).ToActionResult(this);
}
