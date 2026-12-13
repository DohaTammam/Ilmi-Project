using Ilmi.Modules.Family.Application.Abstractions;
using Ilmi.Modules.Family.Application.Common;
using Ilmi.Modules.Family.Application.Dtos;
using Ilmi.Modules.UsersIdentity.Contracts.Services;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Family.Application.Queries.Family;

/// <summary>
/// The caller's dependents (active links only). This is the list UC013 shows after adding a dependent; the View Family use case
/// (what each side sees, the dependent's view of its guardians) is not specified yet, so only these non-sensitive fields are returned.
/// </summary>
public sealed record GetMyFamilyQuery : IQuery<FamilyDto>;

public sealed class GetMyFamilyHandler(ICurrentUser current, FamilyReader reader) : IQueryHandler<GetMyFamilyQuery, FamilyDto>
{
    public async Task<Result<FamilyDto>> HandleAsync(GetMyFamilyQuery q, CancellationToken ct) =>
        current.UserId is { } userId ? await reader.ReadAsync(userId, ct) : FamilyErrors.Unauthenticated;
}

/// <summary>Builds the family list from the links and the Users &amp; Identity directory (Family stores user ids only).</summary>
public sealed class FamilyReader(IFamilyLinkRepository links, IUserDirectory users)
{
    public async Task<FamilyDto> ReadAsync(Guid guardianUserId, CancellationToken ct)
    {
        var dependents = new List<DependentDto>();
        foreach (var link in await links.GetActiveByGuardianAsync(guardianUserId, ct))
        {
            var user = await users.FindAsync(link.DependentUserId, ct);
            if (user is null) continue;               // a link to a missing account is an integrity issue, never shown
            dependents.Add(new DependentDto(user.Id, user.FirstName, user.LastName, user.LifeStage, user.AccountStatus,
                link.LinkMethod.ToString(), link.LinkedAt));
        }
        return new FamilyDto(dependents);
    }
}
