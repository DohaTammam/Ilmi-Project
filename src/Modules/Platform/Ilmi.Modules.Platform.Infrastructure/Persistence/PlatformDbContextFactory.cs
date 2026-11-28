using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ilmi.Modules.Platform.Infrastructure.Persistence;

/// <summary>
/// Used only by the EF tools (<c>dotnet ef migrations add</c>). Creating a migration never connects to a database.
/// Set ILMI_PLATFORM_CONNECTION to point the tools at a real database.
/// </summary>
public sealed class PlatformDbContextFactory : IDesignTimeDbContextFactory<PlatformDbContext>
{
    public PlatformDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ILMI_PLATFORM_CONNECTION") ?? "Server=design-time-only;Database=Ilmi";
        var options = new DbContextOptionsBuilder<PlatformDbContext>()
            .UseSqlServer(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", PlatformDbContext.Schema))
            .Options;
        return new PlatformDbContext(options);
    }
}
