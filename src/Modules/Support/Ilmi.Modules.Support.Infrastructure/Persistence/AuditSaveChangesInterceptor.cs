using Ilmi.Modules.Support.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ilmi.Modules.Support.Infrastructure.Persistence;

/// <summary>
/// Maintains <c>created_at</c> (insert) and <c>updated_at</c> (every modification) of support tickets from the application clock.
/// The SQL defaults are only a safety net. Support tables have no created_by/updated_by columns.
/// </summary>
public sealed class AuditSaveChangesInterceptor(TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, ct);
    }

    private void Apply(DbContext? context)
    {
        if (context is null) return;
        context.ChangeTracker.DetectChanges();
        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var entry in context.ChangeTracker.Entries<SupportTicket>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(x => x.CreatedAt).CurrentValue = now;
                entry.Property(x => x.UpdatedOn).CurrentValue = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(x => x.UpdatedOn).CurrentValue = now;
                entry.Property(x => x.CreatedAt).IsModified = false;
            }
        }
        foreach (var entry in context.ChangeTracker.Entries<TicketAttachment>().Where(e => e.State == EntityState.Added))
            entry.Property(x => x.CreatedAt).CurrentValue = now;
    }
}
