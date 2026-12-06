using Ilmi.Modules.Support.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ilmi.Modules.Support.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers SupportDbContext (schema <c>support</c>). Migrations are never applied automatically.</summary>
    public static IServiceCollection AddSupportInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddDbContext<SupportDbContext>((sp, options) => options
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", SupportDbContext.Schema))
            .AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>()));
        services.AddScoped<Application.Abstractions.ISupportTicketRepository, SupportTicketRepository>();
        services.AddScoped<Application.Abstractions.IUnitOfWork, UnitOfWork>();
        return services;
    }
}
