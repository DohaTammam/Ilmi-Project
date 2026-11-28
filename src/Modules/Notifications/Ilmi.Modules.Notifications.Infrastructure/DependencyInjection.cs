using Ilmi.Modules.Notifications.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ilmi.Modules.Notifications.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers NotificationsDbContext on the <c>notifications</c> schema. The connection string comes from the host; migrations are never applied automatically.</summary>
    public static IServiceCollection AddNotificationsInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuditSaveChangesInterceptor>();
        services.AddDbContext<NotificationsDbContext>((sp, options) => options
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", NotificationsDbContext.Schema))
            .AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>()));
        return services;
    }
}
