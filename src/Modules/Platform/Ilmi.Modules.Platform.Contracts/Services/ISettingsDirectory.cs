using Ilmi.Modules.Platform.Contracts.Dtos;

namespace Ilmi.Modules.Platform.Contracts.Services;

/// <summary>
/// Read-only access to platform.system_settings for other modules (OTP and lock limits, session lifetimes, job intervals).
/// Settings are created by the seed; there is no API to change them yet.
/// </summary>
public interface ISettingsDirectory
{
    /// <summary>The setting with this key (for example <c>otp.expiry_seconds</c>), or null when it does not exist.</summary>
    Task<SystemSettingDto?> FindAsync(string key, CancellationToken ct = default);
}
