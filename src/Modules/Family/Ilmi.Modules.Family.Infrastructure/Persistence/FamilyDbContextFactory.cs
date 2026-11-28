using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ilmi.Modules.Family.Infrastructure.Persistence;

/// <summary>
/// Used only by the EF tools (<c>dotnet ef migrations add</c>). Creating a migration never connects to a database.
/// Set ILMI_FAMILY_CONNECTION to point the tools at a real database.
/// </summary>
public sealed class FamilyDbContextFactory : IDesignTimeDbContextFactory<FamilyDbContext>
{
    public FamilyDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ILMI_FAMILY_CONNECTION") ?? "Server=design-time-only;Database=Ilmi";
        var options = new DbContextOptionsBuilder<FamilyDbContext>()
            .UseSqlServer(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", FamilyDbContext.Schema))
            .Options;
        return new FamilyDbContext(options);
    }
}
