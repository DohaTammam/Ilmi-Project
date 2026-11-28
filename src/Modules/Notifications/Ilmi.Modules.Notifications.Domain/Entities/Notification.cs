namespace Ilmi.Modules.Notifications.Domain.Entities;

/// <summary>notifications.notifications: a row of the in-app notification centre. Soft-deleted through <see cref="DeletedAt"/>.</summary>
public sealed class Notification
{
    private Notification() { }

    public Notification(Guid userId, string templateCode, string? parametersJson, DateTime createdAt)
    {
        UserId = userId; TemplateCode = templateCode; ParametersJson = parametersJson; CreatedAt = createdAt;
    }

    public long Id { get; private set; }
    /// <summary>Logical reference to users.users.id (no foreign key across modules).</summary>
    public Guid UserId { get; private set; }
    public string TemplateCode { get; private set; } = "";
    /// <summary>Values for the text. Never secrets.</summary>
    public string? ParametersJson { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime? ReadAt { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public void MarkRead(DateTime now) { if (!IsRead) { IsRead = true; ReadAt = now; } }
    public void Delete(DateTime now) => DeletedAt ??= now;
}
