using Ilmi.Modules.Notifications.Domain.Enums;

namespace Ilmi.Modules.Notifications.Domain.Entities;

/// <summary>notifications.notification_templates: message types MSG001-MSG005. Holds behaviour, not texts.</summary>
public sealed class NotificationTemplate
{
    private NotificationTemplate() { }

    public NotificationTemplate(string code, TemplateCategory category, bool showsInApp, string? description, DateTime createdAt, bool isActive = true)
    {
        Code = code; Category = category; ShowsInApp = showsInApp; Description = description; IsActive = isActive;
        CreatedAt = createdAt; UpdatedOn = createdAt;
    }

    public string Code { get; private set; } = "";
    public TemplateCategory Category { get; private set; }
    public bool ShowsInApp { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedOn { get; private set; }
}
