using Ilmi.Modules.Notifications.Domain.Enums;

namespace Ilmi.Modules.Notifications.Domain.Entities;

/// <summary>notifications.push_device_tokens: the push token of a user's phone (conditional on a push provider being chosen).</summary>
public sealed class PushDeviceToken
{
    private PushDeviceToken() { }

    public PushDeviceToken(Guid id, Guid userId, string deviceId, DevicePlatform platform, string token, DateTime createdAt)
    {
        Id = id; UserId = userId; DeviceId = deviceId; Platform = platform; Token = token; CreatedAt = createdAt; IsActive = true;
    }

    public Guid Id { get; private set; }
    /// <summary>Logical reference to users.users.id.</summary>
    public Guid UserId { get; private set; }
    public string DeviceId { get; private set; } = "";
    public DevicePlatform Platform { get; private set; }
    public string Token { get; private set; } = "";
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastSeenAt { get; private set; }

    public void Replace(string token, DateTime now) { Token = token; IsActive = true; LastSeenAt = now; }
    public void Deactivate() => IsActive = false;
}
