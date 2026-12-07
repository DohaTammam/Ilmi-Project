using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ilmi.Modules.Notifications.Application.Abstractions;
using Ilmi.Modules.Notifications.Contracts.Dtos;
using Ilmi.Modules.Notifications.Contracts.Services;
using Ilmi.Modules.Notifications.Domain.Entities;
using Ilmi.Modules.Notifications.Domain.Enums;
using Ilmi.Modules.Notifications.Domain.ValueObjects;

namespace Ilmi.Modules.Notifications.Application.Services;

/// <summary>
/// Implements <see cref="INotificationPublisher"/>. The in-app item carries only <c>Parameters</c>; the email delivery carries the real
/// address, the language and all parameters (secret ones included) inside the AES-GCM encrypted payload. Both rows are written in one
/// transaction. Delivery is email only: SMS has no template and push is conditional on a provider (Q13).
/// </summary>
public sealed partial class NotificationPublisher(
    INotificationTemplateRepository templates, INotificationRepository notifications, INotificationDeliveryRepository deliveries,
    IPayloadProtector protector, IUnitOfWork uow, TimeProvider clock) : INotificationPublisher
{
    /// <summary>The decrypted content of an email delivery, for the future sender.</summary>
    public sealed record EmailPayload(string To, string TemplateCode, string? Language, IReadOnlyDictionary<string, string> Parameters);

    public async Task<NotificationPublishResultDto> PublishAsync(NotificationRequestDto request, CancellationToken ct = default)
    {
        var template = string.IsNullOrWhiteSpace(request.TemplateCode) ? null : await templates.GetAsync(request.TemplateCode, ct);
        if (template is null || !template.IsActive) return Rejected("notification.unknown_template");
        if (template.Category is TemplateCategory.Marketing or TemplateCategory.Newsletter)
            return new NotificationPublishResultDto(NotificationPublishOutcome.OptInRequired, null, null, "notification.opt_in_required");
        if (request.Email is not null && !EmailPattern().IsMatch(request.Email.Trim())) return Rejected("notification.email_invalid");
        if (request.Language is not null and not ("ar" or "en")) return Rejected("notification.language_invalid");
        var visible = request.Parameters ?? new Dictionary<string, string>();
        var secret = request.SecretParameters ?? new Dictionary<string, string>();
        if (visible.Keys.Intersect(secret.Keys).Any()) return Rejected("notification.parameter_conflict");

        var inApp = template.ShowsInApp && request.UserId is not null;
        var email = request.Email is not null;
        if (!inApp && !email) return Rejected("notification.no_recipient");

        var now = clock.GetUtcNow().UtcDateTime;
        Notification? notification = null;
        NotificationDelivery? delivery = null;
        await uow.ExecuteInTransactionAsync(async token =>
        {
            if (inApp)
            {
                notification = new Notification(request.UserId!.Value, template.Code, visible.Count == 0 ? null : JsonSerializer.Serialize(visible), now);
                notifications.Add(notification);
                await uow.SaveChangesAsync(token);              // the identity id is needed by the delivery row
            }
            if (email)
            {
                var payload = new EmailPayload(request.Email!.Trim(), template.Code, request.Language,
                    visible.Concat(secret).ToDictionary(p => p.Key, p => p.Value));
                delivery = new NotificationDelivery(notification?.Id, request.UserId, template.Code, DeliveryChannel.Email,
                    RecipientMask.Email(request.Email), protector.Protect(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload))), now);
                deliveries.Add(delivery);
                await uow.SaveChangesAsync(token);
            }
        }, ct);
        return new NotificationPublishResultDto(NotificationPublishOutcome.Published, notification?.Id, delivery?.Id, null);
    }

    private static NotificationPublishResultDto Rejected(string code) => new(NotificationPublishOutcome.Rejected, null, null, code);

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();
}
