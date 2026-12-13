using Ilmi.Modules.Notifications.Contracts.Dtos;

namespace Ilmi.Modules.Notifications.Contracts.Services;

/// <summary>
/// Publishes a message for Users &amp; Identity, Family and other modules. It writes, in one transaction, the in-app item (when the
/// template shows in the app and a user id is given) and a Pending email delivery in the outbox (when an email is given). Sending the
/// email is the job of a delivery sender, which does not exist yet: deliveries stay Pending until it is built.
/// </summary>
public interface INotificationPublisher
{
    Task<NotificationPublishResultDto> PublishAsync(NotificationRequestDto request, CancellationToken ct = default);
}
