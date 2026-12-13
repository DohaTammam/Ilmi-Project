using Ilmi.Modules.Cms.Application.Abstractions;
using Ilmi.Modules.Cms.Domain.Entities;
using Ilmi.Modules.Cms.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ilmi.Modules.Cms.Infrastructure.Persistence;

/// <summary>Read-only queries over the cache. Every query is AsNoTracking and filters on is_published.</summary>
public sealed class CmsContentRepository(CmsDbContext db) : ICmsContentRepository
{
    public async Task<IReadOnlyList<ContentPage>> GetPageAsync(string pageKey, CancellationToken ct) =>
        await db.ContentPages.AsNoTracking().Where(p => p.PageKey == pageKey && p.IsPublished).ToListAsync(ct);

    public async Task<IReadOnlyList<ExhibitionNode>> GetNodesAsync(CancellationToken ct) =>
        await db.ExhibitionNodes.AsNoTracking().Where(n => n.IsPublished).ToListAsync(ct);

    public async Task<IReadOnlyList<ExhibitionNodeTranslation>> GetNodeTranslationsAsync(IReadOnlyCollection<Guid> nodeIds, CancellationToken ct) =>
        nodeIds.Count == 0 ? [] : await db.ExhibitionNodeTranslations.AsNoTracking().Where(t => nodeIds.Contains(t.NodeId)).ToListAsync(ct);

    public async Task<IReadOnlyList<Exhibition>> GetCurrentExhibitionsAsync(DateOnly today, Guid? nodeId, bool trendingOnly, CancellationToken ct)
    {
        var query = db.Exhibitions.AsNoTracking().Where(e => e.IsPublished && (e.AvailabilityTo == null || e.AvailabilityTo >= today));
        if (nodeId is { } node) query = query.Where(e => e.NodeId == node);
        if (trendingOnly) query = query.Where(e => e.IsTrending);
        return await query.ToListAsync(ct);
    }

    public Task<Exhibition?> GetExhibitionAsync(Guid id, CancellationToken ct) =>
        db.Exhibitions.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id && e.IsPublished, ct);

    public async Task<IReadOnlyList<ExhibitionTranslation>> GetExhibitionTranslationsAsync(IReadOnlyCollection<Guid> exhibitionIds, CancellationToken ct) =>
        exhibitionIds.Count == 0 ? [] : await db.ExhibitionTranslations.AsNoTracking().Where(t => exhibitionIds.Contains(t.ExhibitionId)).ToListAsync(ct);

    public async Task<IReadOnlyList<UpdateCategory>> GetUpdateCategoriesAsync(CancellationToken ct) =>
        await db.UpdateCategories.AsNoTracking().Where(c => c.IsPublished).ToListAsync(ct);

    public async Task<(IReadOnlyList<Update> Items, int Total)> GetUpdatesAsync(short? categoryId, UpdateType? type, int skip, int take, CancellationToken ct)
    {
        var query = db.Updates.AsNoTracking().Where(u => u.IsPublished);
        if (categoryId is { } category) query = query.Where(u => u.CategoryId == category);
        if (type is { } t) query = query.Where(u => u.UpdateType == t);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(u => u.PublishedAt).ThenBy(u => u.Id).Skip(skip).Take(take).ToListAsync(ct);
        return (items, total);
    }

    public Task<Update?> GetUpdateAsync(Guid id, CancellationToken ct) =>
        db.Updates.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id && u.IsPublished, ct);

    public async Task<IReadOnlyList<UpdateTranslation>> GetUpdateTranslationsAsync(IReadOnlyCollection<Guid> updateIds, CancellationToken ct) =>
        updateIds.Count == 0 ? [] : await db.UpdateTranslations.AsNoTracking().Where(t => updateIds.Contains(t.UpdateId)).ToListAsync(ct);

    public async Task<IReadOnlyList<Event>> GetUpcomingEventsAsync(DateTime now, int take, CancellationToken ct) =>
        await db.Events.AsNoTracking().Where(e => e.IsPublished && (e.EndsAt ?? e.StartsAt) >= now)
            .OrderBy(e => e.StartsAt).ThenBy(e => e.Id).Take(take).ToListAsync(ct);

    public async Task<IReadOnlyList<EventTranslation>> GetEventTranslationsAsync(IReadOnlyCollection<Guid> eventIds, CancellationToken ct) =>
        eventIds.Count == 0 ? [] : await db.EventTranslations.AsNoTracking().Where(t => eventIds.Contains(t.EventId)).ToListAsync(ct);
}

public sealed class OnboardingRepository(CmsDbContext db) : IOnboardingRepository
{
    public void Add(OnboardingCompletion completion) => db.OnboardingCompletions.Add(completion);

    public Task<OnboardingCompletion?> GetFirstForDeviceAsync(string deviceId, CancellationToken ct) =>
        db.OnboardingCompletions.AsNoTracking().Where(o => o.DeviceId == deviceId).OrderBy(o => o.CompletedAt).ThenBy(o => o.Id).FirstOrDefaultAsync(ct);

    public Task<OnboardingCompletion?> GetAsync(string deviceId, Guid? userId, CancellationToken ct) =>
        db.OnboardingCompletions.AsNoTracking().Where(o => o.DeviceId == deviceId && o.UserId == userId).OrderBy(o => o.Id).FirstOrDefaultAsync(ct);
}

public sealed class UnitOfWork(CmsDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
