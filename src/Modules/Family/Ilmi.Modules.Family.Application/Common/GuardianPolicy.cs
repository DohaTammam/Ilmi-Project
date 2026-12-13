using Ilmi.Modules.UsersIdentity.Contracts.Services;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Family.Application.Common;

/// <summary>
/// Who may act as a guardian (UC013: "a Parent or an adult"): an External account that is Active and open, whose current Rule is
/// Adult or Parent. Teens, Children and Internal users cannot add dependents.
/// </summary>
public sealed class GuardianPolicy(IUserDirectory users)
{
    private static readonly string[] GuardianRules = ["Adult", "Parent"];

    public async Task<Error?> CheckAsync(Guid userId, CancellationToken ct)
    {
        var user = await users.FindAsync(userId, ct);
        if (user is null) return FamilyErrors.Unauthenticated;
        var allowed = user is { UserType: "External", AccountStatus: "Active", IsActive: true } && user.RuleCodes.Any(r => GuardianRules.Contains(r));
        return allowed ? null : FamilyErrors.GuardianNotAllowed;
    }
}
