using System.Text.Json;
using Ilmi.Modules.Cms.Domain.Entities;
using Ilmi.Modules.Cms.Domain.Enums;

namespace Ilmi.Modules.Cms.Application.Dtos;

/// <summary>A text in both languages; the app picks one. Null where the CMS has no translation.</summary>
public sealed record LocalizedTextDto(string? Ar, string? En);

/// <summary>A static page (About, Terms, Privacy, FAQ...). <c>Ar</c>/<c>En</c> are the CMS JSON blocks, rendered by the app.</summary>
public sealed record ContentPageDto(string PageKey, JsonElement? Ar, JsonElement? En, DateTime FetchedAt);

/// <summary>A node of the exhibition tree (Wing, Gallery, Cluster). The client builds the tree from <c>ParentId</c>.</summary>
public sealed record ExhibitionNodeDto(Guid Id, Guid? ParentId, string NodeType, short SortOrder, LocalizedTextDto Name);

/// <summary>An exhibition in a list (Explore, Home trending).</summary>
public sealed record ExhibitionSummaryDto(
    Guid Id, Guid? NodeId, string? Category, string? ImageUrl, DateOnly? AvailabilityFrom, DateOnly? AvailabilityTo,
    bool IsTrending, int? TrendingOrder, byte? TargetAgeMin, byte? TargetAgeMax, LocalizedTextDto Name);

public sealed record ExhibitionDetailDto(
    Guid Id, Guid? NodeId, string? Category, string? ImageUrl, string? VideoUrl, DateOnly? AvailabilityFrom, DateOnly? AvailabilityTo,
    bool IsTrending, byte? TargetAgeMin, byte? TargetAgeMax, LocalizedTextDto Name, LocalizedTextDto Description, LocalizedTextDto Location,
    LocalizedTextDto Price, LocalizedTextDto TargetAudience, LocalizedTextDto Duration, LocalizedTextDto Disclaimer);

public sealed record UpdateCategoryDto(short Id, LocalizedTextDto Name);

/// <summary>A news item or announcement in a list.</summary>
public sealed record UpdateSummaryDto(Guid Id, string UpdateType, short CategoryId, string? ImageUrl, DateTime PublishedAt, LocalizedTextDto Title, LocalizedTextDto Brief);

public sealed record UpdateDetailDto(Guid Id, string UpdateType, short CategoryId, string? ImageUrl, DateTime PublishedAt,
    LocalizedTextDto Title, LocalizedTextDto Brief, LocalizedTextDto Body);

public sealed record UpdatePageDto(IReadOnlyList<UpdateSummaryDto> Items, int Page, int PageSize, int TotalCount);

public sealed record EventDto(Guid Id, DateTime StartsAt, DateTime? EndsAt, string? ImageUrl, LocalizedTextDto Title, LocalizedTextDto Description);

/// <summary>Whether a device has finished the mobile onboarding screens (G12).</summary>
public sealed record OnboardingStatusDto(string DeviceId, bool Completed, DateTime? CompletedAt);

public static class Mapping
{
    /// <summary>Builds the ar/en pair from a translation list (one row per locale).</summary>
    public static LocalizedTextDto Text<T>(IEnumerable<T> translations, Func<T, Locale> locale, Func<T, string?> value)
    {
        var list = translations.ToList();
        return new LocalizedTextDto(list.Where(t => locale(t) == Locale.Ar).Select(value).FirstOrDefault(),
                                    list.Where(t => locale(t) == Locale.En).Select(value).FirstOrDefault());
    }

    public static JsonElement ParseJson(string payload)
    {
        using var doc = JsonDocument.Parse(payload);
        return doc.RootElement.Clone();
    }

    public static ExhibitionSummaryDto ToSummary(this Exhibition e, IEnumerable<ExhibitionTranslation> t) =>
        new(e.Id, e.NodeId, e.Category, e.ImageUrl, e.AvailabilityFrom, e.AvailabilityTo, e.IsTrending, e.TrendingOrder,
            e.TargetAgeMin, e.TargetAgeMax, Text(t, x => x.Locale, x => x.Name));

    public static ExhibitionDetailDto ToDetail(this Exhibition e, IReadOnlyCollection<ExhibitionTranslation> t) =>
        new(e.Id, e.NodeId, e.Category, e.ImageUrl, e.VideoUrl, e.AvailabilityFrom, e.AvailabilityTo, e.IsTrending, e.TargetAgeMin, e.TargetAgeMax,
            Text(t, x => x.Locale, x => x.Name), Text(t, x => x.Locale, x => x.Description), Text(t, x => x.Locale, x => x.Location),
            Text(t, x => x.Locale, x => x.Price), Text(t, x => x.Locale, x => x.TargetAudience), Text(t, x => x.Locale, x => x.Duration),
            Text(t, x => x.Locale, x => x.Disclaimer));

    public static UpdateSummaryDto ToSummary(this Update u, IReadOnlyCollection<UpdateTranslation> t) =>
        new(u.Id, u.UpdateType.ToString(), u.CategoryId, u.ImageUrl, u.PublishedAt, Text(t, x => x.Locale, x => x.Title), Text(t, x => x.Locale, x => x.Brief));

    public static UpdateDetailDto ToDetail(this Update u, IReadOnlyCollection<UpdateTranslation> t) =>
        new(u.Id, u.UpdateType.ToString(), u.CategoryId, u.ImageUrl, u.PublishedAt,
            Text(t, x => x.Locale, x => x.Title), Text(t, x => x.Locale, x => x.Brief), Text(t, x => x.Locale, x => x.Body));
}
