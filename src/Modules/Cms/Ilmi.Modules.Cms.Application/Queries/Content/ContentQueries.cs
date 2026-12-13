using FluentValidation;
using Ilmi.Modules.Cms.Application.Abstractions;
using Ilmi.Modules.Cms.Application.Common;
using Ilmi.Modules.Cms.Application.Dtos;
using Ilmi.Modules.Cms.Domain.Entities;
using Ilmi.Modules.Cms.Domain.Enums;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Cms.Application.Queries.Content;

// All Cms reads are public and come from the local cache only, so they keep working when the CMS is down. Every text carries
// both languages (ar and en); unpublished rows are never returned.

// ============================================================ static pages (UC018 and similar)
/// <summary>A static page in both languages. 404 when neither language is published.</summary>
public sealed record GetContentPageQuery(string PageKey) : IQuery<ContentPageDto>;

public sealed class GetContentPageValidator : AbstractValidator<GetContentPageQuery>
{
    public GetContentPageValidator() =>
        RuleFor(x => x.PageKey).NotEmpty().MaximumLength(50).Matches("^[A-Za-z0-9_-]+$").WithMessage("The page key is 1-50 letters, digits, '-' or '_'.");
}

public sealed class GetContentPageHandler(IValidator<GetContentPageQuery> validator, ICmsContentRepository cms) : IQueryHandler<GetContentPageQuery, ContentPageDto>
{
    public async Task<Result<ContentPageDto>> HandleAsync(GetContentPageQuery q, CancellationToken ct)
    {
        if (await validator.CheckAsync(q, ct) is { } invalid) return invalid;
        var copies = await cms.GetPageAsync(q.PageKey, ct);
        if (copies.Count == 0) return CmsErrors.PageNotFound;
        ContentPage? ar = copies.FirstOrDefault(p => p.Locale == Locale.Ar), en = copies.FirstOrDefault(p => p.Locale == Locale.En);
        return new ContentPageDto(copies[0].PageKey, ar is null ? null : Mapping.ParseJson(ar.Payload), en is null ? null : Mapping.ParseJson(en.Payload),
            copies.Max(p => p.FetchedAt));
    }
}

// ============================================================ Explore (UC009-UC010) and the Home trending list
/// <summary>The published exhibition tree as a flat list, ordered by sort order.</summary>
public sealed record GetExhibitionNodesQuery : IQuery<IReadOnlyList<ExhibitionNodeDto>>;

public sealed class GetExhibitionNodesHandler(ICmsContentRepository cms) : IQueryHandler<GetExhibitionNodesQuery, IReadOnlyList<ExhibitionNodeDto>>
{
    public async Task<Result<IReadOnlyList<ExhibitionNodeDto>>> HandleAsync(GetExhibitionNodesQuery q, CancellationToken ct)
    {
        var nodes = await cms.GetNodesAsync(ct);
        var names = (await cms.GetNodeTranslationsAsync(nodes.Select(n => n.Id).ToList(), ct)).ToLookup(t => t.NodeId);
        return Result.Success<IReadOnlyList<ExhibitionNodeDto>>(nodes.OrderBy(n => n.SortOrder)
            .Select(n => new ExhibitionNodeDto(n.Id, n.ParentId, n.NodeType.ToString(), n.SortOrder, Mapping.Text(names[n.Id], t => t.Locale, t => t.Name)))
            .ToList());
    }
}

/// <summary>
/// Exhibitions for Explore (optionally one node) or the Home trending list. Ended exhibitions (availability_to before today, UTC) are
/// left out; upcoming and open ones are listed with their dates.
/// </summary>
public sealed record GetExhibitionsQuery(Guid? NodeId = null, bool TrendingOnly = false) : IQuery<IReadOnlyList<ExhibitionSummaryDto>>;

public sealed class GetExhibitionsHandler(ICmsContentRepository cms, TimeProvider clock) : IQueryHandler<GetExhibitionsQuery, IReadOnlyList<ExhibitionSummaryDto>>
{
    public async Task<Result<IReadOnlyList<ExhibitionSummaryDto>>> HandleAsync(GetExhibitionsQuery q, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var items = await cms.GetCurrentExhibitionsAsync(today, q.NodeId, q.TrendingOnly, ct);
        var texts = (await cms.GetExhibitionTranslationsAsync(items.Select(e => e.Id).ToList(), ct)).ToLookup(t => t.ExhibitionId);
        var ordered = q.TrendingOnly
            ? items.OrderBy(e => e.TrendingOrder ?? int.MaxValue).ThenBy(e => e.SortOrder)
            : items.OrderBy(e => e.SortOrder);
        return Result.Success<IReadOnlyList<ExhibitionSummaryDto>>(ordered.Select(e => e.ToSummary(texts[e.Id])).ToList());
    }
}

/// <summary>One published exhibition with all its texts, whatever its dates.</summary>
public sealed record GetExhibitionQuery(Guid Id) : IQuery<ExhibitionDetailDto>;

public sealed class GetExhibitionHandler(ICmsContentRepository cms) : IQueryHandler<GetExhibitionQuery, ExhibitionDetailDto>
{
    public async Task<Result<ExhibitionDetailDto>> HandleAsync(GetExhibitionQuery q, CancellationToken ct)
    {
        var exhibition = await cms.GetExhibitionAsync(q.Id, ct);
        if (exhibition is null) return CmsErrors.ExhibitionNotFound;
        return exhibition.ToDetail(await cms.GetExhibitionTranslationsAsync([exhibition.Id], ct));
    }
}

// ============================================================ ilmi Updates (UC011-UC012)
public sealed record GetUpdateCategoriesQuery : IQuery<IReadOnlyList<UpdateCategoryDto>>;

public sealed class GetUpdateCategoriesHandler(ICmsContentRepository cms) : IQueryHandler<GetUpdateCategoriesQuery, IReadOnlyList<UpdateCategoryDto>>
{
    public async Task<Result<IReadOnlyList<UpdateCategoryDto>>> HandleAsync(GetUpdateCategoriesQuery q, CancellationToken ct) =>
        Result.Success<IReadOnlyList<UpdateCategoryDto>>((await cms.GetUpdateCategoriesAsync(ct)).OrderBy(c => c.Id)
            .Select(c => new UpdateCategoryDto(c.Id, new LocalizedTextDto(c.NameAr, c.NameEn))).ToList());
}

/// <summary>
/// Published news and announcements, newest first. <c>Type</c> is <c>News</c> or <c>Announcement</c> (any case); page from 1;
/// 20 per page by default, at most 100.
/// </summary>
public sealed record GetUpdatesQuery(short? CategoryId = null, string? Type = null, int Page = 1, int PageSize = 20) : IQuery<UpdatePageDto>
{
    internal UpdateType? ParsedType => Enum.TryParse<UpdateType>(Type, ignoreCase: true, out var t) ? t : null;
}

public sealed class GetUpdatesValidator : AbstractValidator<GetUpdatesQuery>
{
    public GetUpdatesValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("The page starts at 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100).WithMessage("The page size must be 1 to 100.");
        RuleFor(x => x.Type).Must(t => Enum.GetNames<UpdateType>().Contains(t, StringComparer.OrdinalIgnoreCase))
            .When(x => x.Type is not null).WithMessage("The type must be News or Announcement.");
    }
}

public sealed class GetUpdatesHandler(IValidator<GetUpdatesQuery> validator, ICmsContentRepository cms) : IQueryHandler<GetUpdatesQuery, UpdatePageDto>
{
    public async Task<Result<UpdatePageDto>> HandleAsync(GetUpdatesQuery q, CancellationToken ct)
    {
        if (await validator.CheckAsync(q, ct) is { } invalid) return invalid;
        var (items, total) = await cms.GetUpdatesAsync(q.CategoryId, q.ParsedType, (q.Page - 1) * q.PageSize, q.PageSize, ct);
        var texts = (await cms.GetUpdateTranslationsAsync(items.Select(u => u.Id).ToList(), ct)).ToLookup(t => t.UpdateId);
        return new UpdatePageDto(items.Select(u => u.ToSummary(texts[u.Id].ToList())).ToList(), q.Page, q.PageSize, total);
    }
}

public sealed record GetUpdateQuery(Guid Id) : IQuery<UpdateDetailDto>;

public sealed class GetUpdateHandler(ICmsContentRepository cms) : IQueryHandler<GetUpdateQuery, UpdateDetailDto>
{
    public async Task<Result<UpdateDetailDto>> HandleAsync(GetUpdateQuery q, CancellationToken ct)
    {
        var update = await cms.GetUpdateAsync(q.Id, ct);
        if (update is null) return CmsErrors.UpdateNotFound;
        return update.ToDetail(await cms.GetUpdateTranslationsAsync([update.Id], ct));
    }
}

// ============================================================ Home events (G8; tentative until Q2)
/// <summary>Upcoming published events, soonest first. 20 by default, at most 100.</summary>
public sealed record GetUpcomingEventsQuery(int Limit = 20) : IQuery<IReadOnlyList<EventDto>>;

public sealed class GetUpcomingEventsValidator : AbstractValidator<GetUpcomingEventsQuery>
{
    public GetUpcomingEventsValidator() => RuleFor(x => x.Limit).InclusiveBetween(1, 100).WithMessage("The limit must be 1 to 100.");
}

public sealed class GetUpcomingEventsHandler(IValidator<GetUpcomingEventsQuery> validator, ICmsContentRepository cms, TimeProvider clock)
    : IQueryHandler<GetUpcomingEventsQuery, IReadOnlyList<EventDto>>
{
    public async Task<Result<IReadOnlyList<EventDto>>> HandleAsync(GetUpcomingEventsQuery q, CancellationToken ct)
    {
        if (await validator.CheckAsync(q, ct) is { } invalid) return invalid;
        var events = await cms.GetUpcomingEventsAsync(clock.GetUtcNow().UtcDateTime, q.Limit, ct);
        var texts = (await cms.GetEventTranslationsAsync(events.Select(e => e.Id).ToList(), ct)).ToLookup(t => t.EventId);
        return Result.Success<IReadOnlyList<EventDto>>(events.Select(e => new EventDto(e.Id, e.StartsAt, e.EndsAt, e.ImageUrl,
            Mapping.Text(texts[e.Id], t => t.Locale, t => t.Title), Mapping.Text(texts[e.Id], t => t.Locale, t => t.Description))).ToList());
    }
}
