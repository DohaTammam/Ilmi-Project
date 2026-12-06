using Ilmi.Modules.Support.Application.Abstractions;

namespace Ilmi.Modules.Support.Infrastructure.Persistence;

public sealed class UnitOfWork(SupportDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
