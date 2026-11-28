using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ilmi.Modules.Notifications.Infrastructure.Persistence;

/// <summary>
/// Maintains the audit timestamps on every save: <c>CreatedAt</c> and <c>UpdatedOn</c> (column updated_at) on insert, <c>UpdatedOn</c> on update,
/// for every entity that has those properties. The actor columns (<c>CreatedBy</c>/<c>UpdatedBy</c>) are left to the caller until the
/// application defines a current-user port for this module; NULL means "system". Bulk ExecuteUpdate bypasses this interceptor.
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
        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            if (entry.State == EntityState.Added)
            {
                SetIfDefault(entry, "CreatedAt", now);
                SetIfDefault(entry, "UpdatedOn", now);
            }
            else if (entry.State == EntityState.Modified && entry.Metadata.FindProperty("UpdatedOn") is not null)
            {
                entry.Property("UpdatedOn").CurrentValue = now;
                if (entry.Metadata.FindProperty("CreatedAt") is not null) entry.Property("CreatedAt").IsModified = false;
                if (entry.Metadata.FindProperty("CreatedBy") is not null) entry.Property("CreatedBy").IsModified = false;
            }
        }
    }

    private static void SetIfDefault(EntityEntry entry, string name, DateTime now)
    {
        if (entry.Metadata.FindProperty(name) is null) return;
        var p = entry.Property(name);
        if (p.CurrentValue is DateTime d && d == default) p.CurrentValue = now;
    }
}
