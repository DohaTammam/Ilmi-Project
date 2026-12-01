using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ilmi.Modules.Support.Infrastructure.Persistence;

/// <summary>
/// Used only by the EF tools (<c>dotnet ef migrations add</c>) to build the model; creating a migration never connects to a database.
/// Set ILMI_SUPPORT_CONNECTION to point the tools at a real database.
/// </summary>
public sealed class SupportDbContextFactory : IDesignTimeDbContextFactory<SupportDbContext>
{
    public SupportDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ILMI_SUPPORT_CONNECTION") ?? "Server=design-time-only;Database=Ilmi";
        var options = new DbContextOptionsBuilder<SupportDbContext>()
            .UseSqlServer(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", SupportDbContext.Schema))
            .Options;
        return new SupportDbContext(options);
    }
}
