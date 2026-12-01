using Ilmi.Modules.Cms.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.Cms.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers CmsDbContext (schema <c>cms</c>). Migrations are never applied automatically.</summary>
    public static IServiceCollection AddCmsInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<CmsDbContext>(options => options
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", CmsDbContext.Schema)));
        return services;
    }
}
