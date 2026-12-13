using Ilmi.Modules.Notifications.Application.Abstractions;
using Ilmi.Modules.Notifications.Application.Common;
using Ilmi.Modules.Notifications.Domain.Entities;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Notifications.Application.Commands.Notifications;

// ============================================================ the notification centre (UC020). Only the caller's own, visible items.
/// <summary>Opening a notification marks it read. Idempotent: the first read time is kept.</summary>
public sealed record MarkNotificationReadCommand(long Id) : ICommand<Unit>;

public sealed class MarkNotificationReadHandler(ICurrentUser current, INotificationRepository notifications, IUnitOfWork uow, TimeProvider clock)
    : ICommandHandler<MarkNotificationReadCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(MarkNotificationReadCommand c, CancellationToken ct)
    {
        var found = await OwnVisible.FindAsync(current, notifications, c.Id, ct);
        if (found.IsFailure) return found.Error!;
        found.Value.MarkRead(clock.GetUtcNow().UtcDateTime);
        await uow.SaveChangesAsync(ct);
        return Unit.Value;
    }
}

/// <summary>Delete: soft delete (the row is kept for history).</summary>
public sealed record DeleteNotificationCommand(long Id) : ICommand<Unit>;

public sealed class DeleteNotificationHandler(ICurrentUser current, INotificationRepository notifications, IUnitOfWork uow, TimeProvider clock)
    : ICommandHandler<DeleteNotificationCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(DeleteNotificationCommand c, CancellationToken ct)
    {
        var found = await OwnVisible.FindAsync(current, notifications, c.Id, ct);
        if (found.IsFailure) return found.Error!;
        found.Value.Delete(clock.GetUtcNow().UtcDateTime);
        await uow.SaveChangesAsync(ct);
        return Unit.Value;
    }
}

/// <summary>Clear All: soft-deletes every visible notification of the caller.</summary>
public sealed record ClearAllNotificationsCommand : ICommand<Unit>;

public sealed class ClearAllNotificationsHandler(ICurrentUser current, INotificationRepository notifications, TimeProvider clock)
    : ICommandHandler<ClearAllNotificationsCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(ClearAllNotificationsCommand c, CancellationToken ct)
    {
        if (current.UserId is not { } userId) return NotificationErrors.Unauthenticated;
        await notifications.SoftDeleteAllAsync(userId, clock.GetUtcNow().UtcDateTime, ct);
        return Unit.Value;
    }
}

internal static class OwnVisible
{
    /// <summary>The caller's notification, tracked. Unknown, deleted and another user's notification all give the same not-found error.</summary>
    public static async Task<Result<Notification>> FindAsync(ICurrentUser current, INotificationRepository notifications, long id, CancellationToken ct)
    {
        if (current.UserId is not { } userId) return NotificationErrors.Unauthenticated;
        var notification = await notifications.GetAsync(id, ct);
        if (notification is null || notification.UserId != userId || notification.DeletedAt is not null) return NotificationErrors.NotFound;
        return notification;
    }
}
