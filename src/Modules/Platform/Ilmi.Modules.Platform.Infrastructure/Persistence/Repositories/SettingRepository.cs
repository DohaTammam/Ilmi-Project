using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ilmi.Modules.Platform.Infrastructure.Persistence;

public sealed class SettingRepository(PlatformDbContext db) : ISettingRepository
{
    public async Task<IReadOnlyList<SystemSetting>> GetAllAsync(CancellationToken ct) =>
        await db.SystemSettings.AsNoTracking().ToListAsync(ct);

    public Task<SystemSetting?> GetAsync(string key, CancellationToken ct) =>
        db.SystemSettings.FirstOrDefaultAsync(s => s.SettingKey == key, ct);
}
