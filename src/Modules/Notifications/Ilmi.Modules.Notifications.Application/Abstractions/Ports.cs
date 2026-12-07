using Ilmi.Modules.Notifications.Domain.Entities;

namespace Ilmi.Modules.Notifications.Application.Abstractions;

/// <summary>notifications.notifications: the in-app notification centre.</summary>
public interface INotificationRepository
{
    void Add(Notification notification);
    /// <summary>Tracked. Includes deleted rows; callers check ownership and <c>DeletedAt</c>.</summary>
    Task<Notification?> GetAsync(long id, CancellationToken ct);
    /// <summary>The user's visible (not deleted) notifications, newest first.</summary>
    Task<IReadOnlyList<Notification>> ListVisibleAsync(Guid userId, int skip, int take, CancellationToken ct);
    Task<int> CountVisibleAsync(Guid userId, CancellationToken ct);
    Task<int> CountUnreadAsync(Guid userId, CancellationToken ct);
    /// <summary>Clear All: soft-deletes every visible notification of the user in one statement. Returns how many were cleared.</summary>
    Task<int> SoftDeleteAllAsync(Guid userId, DateTime now, CancellationToken ct);
}

/// <summary>notifications.notification_templates (seeded, read-only).</summary>
public interface INotificationTemplateRepository
{
    Task<NotificationTemplate?> GetAsync(string code, CancellationToken ct);
    Task<IReadOnlyList<NotificationTemplate>> GetAllAsync(CancellationToken ct);
}

/// <summary>notifications.notification_deliveries: the outbox.</summary>
public interface INotificationDeliveryRepository
{
    void Add(NotificationDelivery delivery);
}

/// <summary>The only way the Notifications use cases commit.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
    /// <summary>Runs the work, with its SaveChanges calls, in one database transaction.</summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> work, CancellationToken ct);
}

/// <summary>The signed-in user of the request (from the Users &amp; Identity session).</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
}

/// <summary>Authenticated encryption of outbox payloads (they hold the real address and possibly a generated password).</summary>
public interface IPayloadProtector
{
    byte[] Protect(byte[] plaintext);
    byte[] Unprotect(byte[] ciphertext);
}
