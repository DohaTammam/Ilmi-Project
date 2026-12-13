using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Application.Dtos;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Application.Queries.Settings;

/// <summary>Every system setting, ordered by key. Public.</summary>
public sealed record GetSettingsQuery : IQuery<IReadOnlyList<SettingDto>>;

public sealed class GetSettingsHandler(ISettingRepository settings) : IQueryHandler<GetSettingsQuery, IReadOnlyList<SettingDto>>
{
    public async Task<Result<IReadOnlyList<SettingDto>>> HandleAsync(GetSettingsQuery q, CancellationToken ct) =>
        Result.Success<IReadOnlyList<SettingDto>>((await settings.GetAllAsync(ct)).OrderBy(s => s.SettingKey, StringComparer.Ordinal).Select(s => s.ToDto()).ToList());
}
