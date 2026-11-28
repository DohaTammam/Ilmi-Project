using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ilmi.Modules.Notifications.Infrastructure.Persistence;

/// <summary>
/// Used only by the EF tools (<c>dotnet ef migrations add</c>). Creating a migration never connects to a database.
/// Set ILMI_NOTIFICATIONS_CONNECTION to point the tools at a real database.
/// </summary>
public sealed class NotificationsDbContextFactory : IDesignTimeDbContextFactory<NotificationsDbContext>
{
    public NotificationsDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ILMI_NOTIFICATIONS_CONNECTION") ?? "Server=design-time-only;Database=Ilmi";
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseSqlServer(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", NotificationsDbContext.Schema))
            .Options;
        return new NotificationsDbContext(options);
    }
}
