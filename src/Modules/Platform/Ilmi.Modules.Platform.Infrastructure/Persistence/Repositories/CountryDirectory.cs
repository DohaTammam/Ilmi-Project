using Ilmi.Modules.Platform.Contracts.Dtos;
using Ilmi.Modules.Platform.Contracts.Services;
using Microsoft.EntityFrameworkCore;

namespace Ilmi.Modules.Platform.Infrastructure.Persistence;

/// <summary>Implements the public <see cref="ICountryDirectory"/> contract over platform.country_calling_codes.</summary>
public sealed class CountryDirectory(PlatformDbContext db) : ICountryDirectory
{
    public Task<CountryCallingCodeDto?> FindAsync(short countryId, CancellationToken ct = default) =>
        db.Set<Domain.Entities.CountryCallingCode>().AsNoTracking().Where(c => c.Id == countryId)
            .Select(c => new CountryCallingCodeDto(c.Id, c.CallingCode, c.MinLength, c.MaxLength, c.IsActive))
            .FirstOrDefaultAsync(ct);
}
