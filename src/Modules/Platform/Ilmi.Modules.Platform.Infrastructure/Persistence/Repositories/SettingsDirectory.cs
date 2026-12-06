using Ilmi.Modules.Platform.Contracts.Dtos;
using Ilmi.Modules.Platform.Contracts.Services;
using Microsoft.EntityFrameworkCore;

namespace Ilmi.Modules.Platform.Infrastructure.Persistence;

/// <summary>Implements the public <see cref="ISettingsDirectory"/> contract over platform.system_settings.</summary>
public sealed class SettingsDirectory(PlatformDbContext db) : ISettingsDirectory
{
    public async Task<SystemSettingDto?> FindAsync(string key, CancellationToken ct = default)
    {
        var setting = await db.SystemSettings.AsNoTracking().FirstOrDefaultAsync(s => s.SettingKey == key, ct);
        return setting is null ? null : new SystemSettingDto(setting.SettingKey, setting.SettingValue, setting.ValueType.ToString());
    }
}
