namespace Ilmi.Modules.Notifications.Contracts.Dtos;

/// <summary>
/// One message to publish (for example MSG003 to a new dependent).
/// </summary>
/// <param name="TemplateCode">MSG001-MSG005.</param>
/// <param name="UserId">The recipient account. Needed for the in-app item; null when there is no account yet (email only).</param>
/// <param name="Email">Where to send the email. Null = no email delivery.</param>
/// <param name="Language">"ar" or "en": the language the sender renders the email in. Null = the sender's default.</param>
/// <param name="Parameters">Values for the text (for example User_Name). Shown in the in-app item. Never secrets.</param>
/// <param name="SecretParameters">Values for the email only (for example Generated_Password). They go only into the encrypted delivery
/// payload, which is cleared once the message is sent, and never into the in-app item.</param>
public sealed record NotificationRequestDto(
    string TemplateCode, Guid? UserId, string? Email, string? Language,
    IReadOnlyDictionary<string, string>? Parameters = null, IReadOnlyDictionary<string, string>? SecretParameters = null);

public enum NotificationPublishOutcome
{
    /// <summary>The in-app item and/or the email delivery were stored.</summary>
    Published,
    /// <summary>The request was not valid (unknown or inactive template, bad email, nothing to deliver). Nothing was stored.</summary>
    Rejected,
    /// <summary>A Marketing or Newsletter template: the user's opt-in cannot be checked yet, so nothing is sent (G14). None exists in Phase 1.</summary>
    OptInRequired
}

/// <param name="NotificationId">The in-app item, when one was created.</param>
/// <param name="DeliveryId">The email delivery (outbox row, status Pending), when one was created.</param>
/// <param name="ErrorCode">Stable code when not Published.</param>
public sealed record NotificationPublishResultDto(NotificationPublishOutcome Outcome, long? NotificationId, long? DeliveryId, string? ErrorCode);
