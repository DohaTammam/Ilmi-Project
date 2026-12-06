using Ilmi.Modules.Platform.Domain.Entities;

namespace Ilmi.Modules.Platform.Application.Abstractions;

/// <summary>Read access to platform.country_calling_codes for the country dropdown.</summary>
public interface ICountryRepository
{
    /// <summary>Active countries only, in display order (sort_order).</summary>
    Task<IReadOnlyList<CountryCallingCode>> GetActiveAsync(CancellationToken ct);
}
