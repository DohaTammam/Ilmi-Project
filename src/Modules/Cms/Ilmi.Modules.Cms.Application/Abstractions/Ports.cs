using Ilmi.Modules.Cms.Domain.Entities;

namespace Ilmi.Modules.Cms.Application.Abstractions;

/// <summary>
/// Read access to the CMS cache (cms schema). The cache is written only by the sync job (not built yet: Q26/Q2); every method here is
/// read-only and returns published rows only.
/// </summary>
public interface ICmsContentRepository
{
    Task<IReadOnlyList<ContentPage>> GetPageAsync(string pageKey, CancellationToken ct);

    Task<IReadOnlyList<ExhibitionNode>> GetNodesAsync(CancellationToken ct);
    Task<IReadOnlyList<ExhibitionNodeTranslation>> GetNodeTranslationsAsync(IReadOnlyCollection<Guid> nodeIds, CancellationToken ct);

    /// <summary>Published exhibitions that have not ended before <paramref name="today"/>, optionally in one node or trending only.</summary>
    Task<IReadOnlyList<Exhibition>> GetCurrentExhibitionsAsync(DateOnly today, Guid? nodeId, bool trendingOnly, CancellationToken ct);
    Task<Exhibition?> GetExhibitionAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ExhibitionTranslation>> GetExhibitionTranslationsAsync(IReadOnlyCollection<Guid> exhibitionIds, CancellationToken ct);

    Task<IReadOnlyList<UpdateCategory>> GetUpdateCategoriesAsync(CancellationToken ct);
    /// <summary>Published updates, newest first, optionally filtered.</summary>
    Task<(IReadOnlyList<Update> Items, int Total)> GetUpdatesAsync(short? categoryId, Domain.Enums.UpdateType? type, int skip, int take, CancellationToken ct);
    Task<Update?> GetUpdateAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<UpdateTranslation>> GetUpdateTranslationsAsync(IReadOnlyCollection<Guid> updateIds, CancellationToken ct);

    /// <summary>Published events that have not ended at <paramref name="now"/> (an event without an end counts until it starts), soonest first.</summary>
    Task<IReadOnlyList<Event>> GetUpcomingEventsAsync(DateTime now, int take, CancellationToken ct);
    Task<IReadOnlyList<EventTranslation>> GetEventTranslationsAsync(IReadOnlyCollection<Guid> eventIds, CancellationToken ct);
}

/// <summary>cms.onboarding_completions: application data (not cache).</summary>
public interface IOnboardingRepository
{
    void Add(OnboardingCompletion completion);
    /// <summary>The first completion recorded for the device (any user), or null.</summary>
    Task<OnboardingCompletion?> GetFirstForDeviceAsync(string deviceId, CancellationToken ct);
    /// <summary>The completion of this device for this user (null user = guest), or null.</summary>
    Task<OnboardingCompletion?> GetAsync(string deviceId, Guid? userId, CancellationToken ct);
}

/// <summary>The only way the Cms use cases commit.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>The signed-in user of the request, if any (from the Users &amp; Identity session). Guests are normal here.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
}
