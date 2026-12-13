using Ilmi.Modules.Notifications.Application.Abstractions;
using Ilmi.Modules.Notifications.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ilmi.Modules.Notifications.Infrastructure.Persistence;

public sealed class NotificationRepository(NotificationsDbContext db) : INotificationRepository
{
    public void Add(Notification notification) => db.Notifications.Add(notification);

    public Task<Notification?> GetAsync(long id, CancellationToken ct) => db.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct);

    public async Task<IReadOnlyList<Notification>> ListVisibleAsync(Guid userId, int skip, int take, CancellationToken ct) =>
        await db.Notifications.AsNoTracking().Where(n => n.UserId == userId && n.DeletedAt == null)
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id).Skip(skip).Take(take).ToListAsync(ct);

    public Task<int> CountVisibleAsync(Guid userId, CancellationToken ct) =>
        db.Notifications.CountAsync(n => n.UserId == userId && n.DeletedAt == null, ct);

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken ct) =>
        db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead && n.DeletedAt == null, ct);

    /// <summary>One UPDATE statement. The table has no audit columns, so bypassing the interceptor loses nothing.</summary>
    public Task<int> SoftDeleteAllAsync(Guid userId, DateTime now, CancellationToken ct) =>
        db.Notifications.Where(n => n.UserId == userId && n.DeletedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.DeletedAt, now), ct);
}

public sealed class NotificationTemplateRepository(NotificationsDbContext db) : INotificationTemplateRepository
{
    public Task<NotificationTemplate?> GetAsync(string code, CancellationToken ct) =>
        db.NotificationTemplates.AsNoTracking().FirstOrDefaultAsync(t => t.Code == code, ct);

    public async Task<IReadOnlyList<NotificationTemplate>> GetAllAsync(CancellationToken ct) =>
        await db.NotificationTemplates.AsNoTracking().ToListAsync(ct);
}

public sealed class NotificationDeliveryRepository(NotificationsDbContext db) : INotificationDeliveryRepository
{
    public void Add(NotificationDelivery delivery) => db.NotificationDeliveries.Add(delivery);
}

public sealed class UnitOfWork(NotificationsDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> work, CancellationToken ct) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await work(ct);
            await tx.CommitAsync(ct);
        });
}
