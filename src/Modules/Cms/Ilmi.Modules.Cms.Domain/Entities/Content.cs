using Ilmi.Modules.Cms.Domain.Enums;

namespace Ilmi.Modules.Cms.Domain.Entities;

/// <summary>Static page (About, Terms, FAQ...) as JSON blocks. One row per page per language; the page key identifies the page, so there is no source id.</summary>
public sealed class ContentPage : CacheEntity
{
    private ContentPage() { }

    public ContentPage(string pageKey, Locale locale, string payload, string sourceHash, bool isPublished, DateTime? sourceUpdatedAt, DateTime fetchedAt)
    {
        PageKey = pageKey; Locale = locale; Payload = payload;
        SetCache(sourceHash, isPublished, sourceUpdatedAt, fetchedAt);
    }

    public string PageKey { get; private set; } = "";
    public Locale Locale { get; private set; }
    public string Payload { get; private set; } = "{}";
}

/// <summary>Wing, Gallery or Cluster in the exhibition tree.</summary>
public sealed class ExhibitionNode : CacheEntity
{
    private ExhibitionNode() { }

    public ExhibitionNode(Guid id, Guid? parentId, NodeType nodeType, short sortOrder, string sourceId, string sourceHash,
        bool isPublished, DateTime? sourceUpdatedAt, DateTime fetchedAt)
    {
        Id = id; ParentId = parentId; NodeType = nodeType; SortOrder = sortOrder; SourceId = sourceId;
        SetCache(sourceHash, isPublished, sourceUpdatedAt, fetchedAt);
    }

    public Guid Id { get; private set; }
    public Guid? ParentId { get; private set; }
    public NodeType NodeType { get; private set; }
    public short SortOrder { get; private set; }
    public string SourceId { get; private set; } = "";
}

public sealed class ExhibitionNodeTranslation
{
    private ExhibitionNodeTranslation() { }

    public ExhibitionNodeTranslation(Guid nodeId, Locale locale, string name) { NodeId = nodeId; Locale = locale; Name = name; }

    public Guid NodeId { get; private set; }
    public Locale Locale { get; private set; }
    public string Name { get; private set; } = "";
}

public sealed class Exhibition : CacheEntity
{
    private Exhibition() { }

    public Exhibition(Guid id, Guid? nodeId, string sourceId, string sourceHash, bool isPublished, DateTime? sourceUpdatedAt, DateTime fetchedAt)
    {
        Id = id; NodeId = nodeId; SourceId = sourceId;
        SetCache(sourceHash, isPublished, sourceUpdatedAt, fetchedAt);
    }

    public Guid Id { get; private set; }
    public Guid? NodeId { get; private set; }
    /// <summary>Provisional: values to be confirmed with the CMS.</summary>
    public string? Category { get; private set; }
    public string? ImageUrl { get; private set; }
    public string? VideoUrl { get; private set; }
    public DateOnly? AvailabilityFrom { get; private set; }
    public DateOnly? AvailabilityTo { get; private set; }
    public bool IsTrending { get; private set; }
    public int? TrendingOrder { get; private set; }
    public byte? TargetAgeMin { get; private set; }
    public byte? TargetAgeMax { get; private set; }
    public short SortOrder { get; private set; }
    public string SourceId { get; private set; } = "";
}

public sealed class ExhibitionTranslation
{
    private ExhibitionTranslation() { }

    public ExhibitionTranslation(Guid exhibitionId, Locale locale, string name) { ExhibitionId = exhibitionId; Locale = locale; Name = name; }

    public Guid ExhibitionId { get; private set; }
    public Locale Locale { get; private set; }
    public string Name { get; private set; } = "";
    public string? Description { get; private set; }
    public string? Location { get; private set; }
    /// <summary>Formatted text sent by the CMS, not a number.</summary>
    public string? Price { get; private set; }
    public string? TargetAudience { get; private set; }
    public string? Duration { get; private set; }
    public string? Disclaimer { get; private set; }
}

public sealed class UpdateCategory : CacheEntity
{
    private UpdateCategory() { }

    public UpdateCategory(string nameEn, string nameAr, string sourceId, string sourceHash, bool isPublished, DateTime? sourceUpdatedAt, DateTime fetchedAt)
    {
        NameEn = nameEn; NameAr = nameAr; SourceId = sourceId;
        SetCache(sourceHash, isPublished, sourceUpdatedAt, fetchedAt);
    }

    public short Id { get; private set; }
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public string SourceId { get; private set; } = "";
}

/// <summary>A news item or announcement.</summary>
public sealed class Update : CacheEntity
{
    private Update() { }

    public Update(Guid id, UpdateType updateType, short categoryId, DateTime publishedAt, string sourceId, string sourceHash,
        bool isPublished, DateTime? sourceUpdatedAt, DateTime fetchedAt)
    {
        Id = id; UpdateType = updateType; CategoryId = categoryId; PublishedAt = publishedAt; SourceId = sourceId;
        SetCache(sourceHash, isPublished, sourceUpdatedAt, fetchedAt);
    }

    public Guid Id { get; private set; }
    public UpdateType UpdateType { get; private set; }
    public short CategoryId { get; private set; }
    public string? ImageUrl { get; private set; }
    public DateTime PublishedAt { get; private set; }
    public string SourceId { get; private set; } = "";
}

public sealed class UpdateTranslation
{
    private UpdateTranslation() { }

    public UpdateTranslation(Guid updateId, Locale locale, string title) { UpdateId = updateId; Locale = locale; Title = title; }

    public Guid UpdateId { get; private set; }
    public Locale Locale { get; private set; }
    public string Title { get; private set; } = "";
    public string? Brief { get; private set; }
    public string? Body { get; private set; }
}

/// <summary>Home-page event. TENTATIVE: the source system is not known yet (Q2). Unique on (SourceSystem, SourceId).</summary>
public sealed class Event : CacheEntity
{
    private Event() { }

    public Event(Guid id, string sourceSystem, string sourceId, DateTime startsAt, string sourceHash, bool isPublished,
        DateTime? sourceUpdatedAt, DateTime fetchedAt)
    {
        Id = id; SourceSystem = sourceSystem; SourceId = sourceId; StartsAt = startsAt;
        SetCache(sourceHash, isPublished, sourceUpdatedAt, fetchedAt);
    }

    public Guid Id { get; private set; }
    public string SourceSystem { get; private set; } = "";
    public string SourceId { get; private set; } = "";
    public DateTime StartsAt { get; private set; }
    public DateTime? EndsAt { get; private set; }
    public string? ImageUrl { get; private set; }
    public string? RawPayload { get; private set; }
}

public sealed class EventTranslation
{
    private EventTranslation() { }

    public EventTranslation(Guid eventId, Locale locale, string title) { EventId = eventId; Locale = locale; Title = title; }

    public Guid EventId { get; private set; }
    public Locale Locale { get; private set; }
    public string Title { get; private set; } = "";
    public string? Description { get; private set; }
}

/// <summary>A device finished the mobile onboarding screens. Application data, not cache. Guests have no user id.</summary>
public sealed class OnboardingCompletion
{
    private OnboardingCompletion() { }

    public OnboardingCompletion(Guid? userId, string deviceId, DevicePlatform? platform, DateTime completedAt)
    {
        UserId = userId; DeviceId = deviceId; Platform = platform; CompletedAt = completedAt;
    }

    public long Id { get; private set; }
    /// <summary>Logical reference to users.users (no foreign key across modules).</summary>
    public Guid? UserId { get; private set; }
    public string DeviceId { get; private set; } = "";
    public DevicePlatform? Platform { get; private set; }
    public DateTime CompletedAt { get; private set; }
}
