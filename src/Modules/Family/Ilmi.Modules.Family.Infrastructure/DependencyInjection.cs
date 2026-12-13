using Ilmi.Modules.Family.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ilmi.Modules.Family.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers FamilyDbContext on the <c>family</c> schema and the repositories. The connection string comes from the host; migrations are never applied automatically.</summary>
    public static IServiceCollection AddFamilyInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuditSaveChangesInterceptor>();
        services.AddDbContext<FamilyDbContext>((sp, options) => options
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", FamilyDbContext.Schema))
            .AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>()));
        services.AddScoped<Application.Abstractions.IFamilyLinkRepository, FamilyLinkRepository>();
        services.AddScoped<Application.Abstractions.IUnitOfWork, UnitOfWork>();
        return services;
    }
}
