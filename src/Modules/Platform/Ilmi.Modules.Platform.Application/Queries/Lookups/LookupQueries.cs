using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Application.Dtos;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Application.Queries.Lookups;

/// <summary>The country dropdown of every mobile-number field (registration, Contact Us). Public.</summary>
public sealed record GetCountriesQuery : IQuery<IReadOnlyList<CountryDto>>;

public sealed class GetCountriesHandler(ICountryRepository countries) : IQueryHandler<GetCountriesQuery, IReadOnlyList<CountryDto>>
{
    public async Task<Result<IReadOnlyList<CountryDto>>> HandleAsync(GetCountriesQuery q, CancellationToken ct) =>
        Result.Success<IReadOnlyList<CountryDto>>((await countries.GetActiveAsync(ct)).Select(c => c.ToDto()).ToList());
}
