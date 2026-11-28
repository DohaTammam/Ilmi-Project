using Ilmi.Modules.Platform.Contracts.Dtos;

namespace Ilmi.Modules.Platform.Contracts.Services;

/// <summary>Public read access to the country catalogue. Other modules store a country id without a foreign key and check it through this port.</summary>
public interface ICountryDirectory
{
    Task<CountryCallingCodeDto?> FindAsync(short countryId, CancellationToken ct = default);
}
