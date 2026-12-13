using Ilmi.Modules.Cms.Application.Commands.Onboarding;
using Ilmi.Modules.Cms.Application.Dtos;
using Ilmi.Modules.Cms.Application.Queries.Content;
using Ilmi.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ilmi.Modules.Cms.Presentation.Controllers;

// Every content endpoint is public, reads the local CMS cache only and returns both languages (ar and en).
// The cache is filled by a sync job that does not exist yet (Q26/Q2): until then lists are empty and details answer 404.

/// <summary>Static pages: About, Terms, Privacy, FAQ... (UC018 and similar).</summary>
[ApiController]
[Route("api/pages")]
[Produces("application/json")]
public sealed class PagesController : ControllerBase
{
    /// <summary>A static page (for example <c>terms</c>) as the CMS JSON blocks in ar and en.</summary>
    [HttpGet("{pageKey}")]
    [ProducesResponseType<ContentPageDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPage(string pageKey,
        [FromServices] IQueryHandler<GetContentPageQuery, ContentPageDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetContentPageQuery(pageKey), ct)).ToActionResult(this);
}

/// <summary>Explore (UC009-UC010) and the Home trending list.</summary>
[ApiController]
[Route("api/explore")]
[Produces("application/json")]
public sealed class ExploreController : ControllerBase
{
    /// <summary>The exhibition tree (Wing, Gallery, Cluster) as a flat list; build the tree from parentId.</summary>
    [HttpGet("nodes")]
    [ProducesResponseType<IReadOnlyList<ExhibitionNodeDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNodes(
        [FromServices] IQueryHandler<GetExhibitionNodesQuery, IReadOnlyList<ExhibitionNodeDto>> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetExhibitionNodesQuery(), ct)).ToActionResult(this);

    /// <summary>Exhibitions that have not ended, optionally in one node, in display order.</summary>
    [HttpGet("exhibitions")]
    [ProducesResponseType<IReadOnlyList<ExhibitionSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetExhibitions([FromQuery] Guid? nodeId,
        [FromServices] IQueryHandler<GetExhibitionsQuery, IReadOnlyList<ExhibitionSummaryDto>> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetExhibitionsQuery(nodeId), ct)).ToActionResult(this);

    /// <summary>The Home trending list: trending exhibitions that have not ended, by trending order.</summary>
    [HttpGet("exhibitions/trending")]
    [ProducesResponseType<IReadOnlyList<ExhibitionSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTrending(
        [FromServices] IQueryHandler<GetExhibitionsQuery, IReadOnlyList<ExhibitionSummaryDto>> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetExhibitionsQuery(TrendingOnly: true), ct)).ToActionResult(this);

    /// <summary>One published exhibition with all its texts.</summary>
    [HttpGet("exhibitions/{id:guid}")]
    [ProducesResponseType<ExhibitionDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetExhibition(Guid id,
        [FromServices] IQueryHandler<GetExhibitionQuery, ExhibitionDetailDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetExhibitionQuery(id), ct)).ToActionResult(this);
}

/// <summary>ilmi Updates: news and announcements (UC011-UC012).</summary>
[ApiController]
[Route("api/updates")]
[Produces("application/json")]
public sealed class UpdatesController : ControllerBase
{
    /// <summary>The categories (filter chips).</summary>
    [HttpGet("categories")]
    [ProducesResponseType<IReadOnlyList<UpdateCategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories(
        [FromServices] IQueryHandler<GetUpdateCategoriesQuery, IReadOnlyList<UpdateCategoryDto>> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetUpdateCategoriesQuery(), ct)).ToActionResult(this);

    /// <summary>Published updates, newest first. Optional categoryId and type (News, Announcement); page from 1, pageSize 1-100 (default 20).</summary>
    [HttpGet]
    [ProducesResponseType<UpdatePageDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUpdates([FromQuery] short? categoryId, [FromQuery] string? type,
        [FromServices] IQueryHandler<GetUpdatesQuery, UpdatePageDto> handler, CancellationToken ct,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        (await handler.HandleAsync(new GetUpdatesQuery(categoryId, type, page, pageSize), ct)).ToActionResult(this);

    /// <summary>One published update with its full text.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<UpdateDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUpdate(Guid id,
        [FromServices] IQueryHandler<GetUpdateQuery, UpdateDetailDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetUpdateQuery(id), ct)).ToActionResult(this);
}

/// <summary>Home-page events (G8). Tentative: the source system is open (Q2).</summary>
[ApiController]
[Route("api/events")]
[Produces("application/json")]
public sealed class EventsController : ControllerBase
{
    /// <summary>Upcoming published events (not yet ended), soonest first. limit 1-100 (default 20).</summary>
    [HttpGet("upcoming")]
    [ProducesResponseType<IReadOnlyList<EventDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUpcoming(
        [FromServices] IQueryHandler<GetUpcomingEventsQuery, IReadOnlyList<EventDto>> handler, CancellationToken ct, [FromQuery] int limit = 20) =>
        (await handler.HandleAsync(new GetUpcomingEventsQuery(limit), ct)).ToActionResult(this);
}

/// <summary>Mobile onboarding (G12): shown once per device. Guests included.</summary>
[ApiController]
[Route("api/onboarding")]
[Produces("application/json")]
public sealed class OnboardingController : ControllerBase
{
    /// <summary>Whether this device has finished onboarding (by anyone).</summary>
    [HttpGet("{deviceId}")]
    [ProducesResponseType<OnboardingStatusDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus(string deviceId,
        [FromServices] IQueryHandler<GetOnboardingStatusQuery, OnboardingStatusDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(new GetOnboardingStatusQuery(deviceId), ct)).ToActionResult(this);

    /// <summary>
    /// Records that the device finished onboarding. Public; a valid session bearer token also records the user. Repeating it returns the
    /// first completion.
    /// </summary>
    [HttpPost]
    [Authorize(AuthenticationSchemes = CmsAuthentication.SessionScheme)]
    [AllowAnonymous]
    [ProducesResponseType<OnboardingStatusDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Complete([FromBody] CompleteOnboardingCommand command,
        [FromServices] ICommandHandler<CompleteOnboardingCommand, OnboardingStatusDto> handler, CancellationToken ct) =>
        (await handler.HandleAsync(command, ct)).ToActionResult(this);
}
