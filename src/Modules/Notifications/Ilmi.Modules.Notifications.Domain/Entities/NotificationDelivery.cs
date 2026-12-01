using Ilmi.Modules.Notifications.Domain.Enums;

namespace Ilmi.Modules.Notifications.Domain.Entities;

/// <summary>notifications.notification_deliveries: the outbox. One row per email, SMS or push message to send.</summary>
public sealed class NotificationDelivery
{
    private NotificationDelivery() { }

    public NotificationDelivery(long? notificationId, Guid? userId, string templateCode, DeliveryChannel channel,
        string recipientMasked, byte[]? payloadEncrypted, DateTime createdAt)
    {
        NotificationId = notificationId; UserId = userId; TemplateCode = templateCode; Channel = channel;
        RecipientMasked = recipientMasked; PayloadEncrypted = payloadEncrypted; CreatedAt = createdAt;
        Status = DeliveryStatus.Pending;
    }

    public long Id { get; private set; }
    /// <summary>Null for messages without an in-app row (OTP, generated password).</summary>
    public long? NotificationId { get; private set; }
    /// <summary>Logical reference to users.users.id. Null when there is no account yet.</summary>
    public Guid? UserId { get; private set; }
    public string TemplateCode { get; private set; } = "";
    public DeliveryChannel Channel { get; private set; }
    public string RecipientMasked { get; private set; } = "";
    /// <summary>Encrypted content. Cleared once the message is sent.</summary>
    public byte[]? PayloadEncrypted { get; private set; }
    public DeliveryStatus Status { get; private set; }
    public byte AttemptCount { get; private set; }
    public DateTime? NextAttemptAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public string? LastError { get; private set; }
    public string? ProviderMessageId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public void MarkSent(DateTime now, string? providerMessageId)
    {
        Status = DeliveryStatus.Sent; SentAt = now; ProviderMessageId = providerMessageId;
        PayloadEncrypted = null; NextAttemptAt = null; LastError = null; AttemptCount++;
    }

    public void MarkAttemptFailed(string error, DateTime? nextAttemptAt, bool giveUp)
    {
        AttemptCount++;
        LastError = error.Length > 500 ? error[..500] : error;
        NextAttemptAt = giveUp ? null : nextAttemptAt;
        if (giveUp) Status = DeliveryStatus.Failed;
    }
}
