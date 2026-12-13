using Ilmi.Modules.Family.Application.Abstractions;
using Ilmi.Modules.Family.Domain.Entities;
using Ilmi.Modules.Family.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ilmi.Modules.Family.Infrastructure.Persistence;

public sealed class FamilyLinkRepository(FamilyDbContext db) : IFamilyLinkRepository
{
    public void Add(FamilyLink link) => db.FamilyLinks.Add(link);

    public async Task<IReadOnlyList<FamilyLink>> GetActiveByGuardianAsync(Guid guardianUserId, CancellationToken ct) =>
        await db.FamilyLinks.AsNoTracking().Where(l => l.GuardianUserId == guardianUserId && l.Status == LinkStatus.Active)
            .OrderBy(l => l.LinkedAt).ThenBy(l => l.Id).ToListAsync(ct);
}

public sealed class UnitOfWork(FamilyDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
