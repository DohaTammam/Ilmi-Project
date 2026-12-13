using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ilmi.Modules.Platform.Infrastructure.Persistence;

public sealed class CountryRepository(PlatformDbContext db) : ICountryRepository
{
    public async Task<IReadOnlyList<CountryCallingCode>> GetActiveAsync(CancellationToken ct) =>
        await db.CountryCallingCodes.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.SortOrder).ToListAsync(ct);
}
