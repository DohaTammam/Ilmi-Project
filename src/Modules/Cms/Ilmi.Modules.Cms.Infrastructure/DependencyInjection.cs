using Ilmi.Modules.Cms.Application.Abstractions;
using Ilmi.Modules.Cms.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ilmi.Modules.Cms.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers CmsDbContext (schema <c>cms</c>) and the repositories. Migrations are never applied automatically.</summary>
    public static IServiceCollection AddCmsInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<CmsDbContext>(options => options
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", CmsDbContext.Schema)));
        services.AddScoped<ICmsContentRepository, CmsContentRepository>();
        services.AddScoped<IOnboardingRepository, OnboardingRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
