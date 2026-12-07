using Ilmi.Modules.Notifications.Application.Abstractions;
using Ilmi.Modules.Notifications.Infrastructure.ExternalServices;
using Ilmi.Modules.Notifications.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ilmi.Modules.Notifications.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers NotificationsDbContext on the <c>notifications</c> schema, the repositories and the outbox encryption. The connection string
    /// and the crypto options come from the host; migrations are never applied automatically. Without a payload key the protector fails on
    /// first use (publishing an email), never silently.
    /// </summary>
    public static IServiceCollection AddNotificationsInfrastructure(this IServiceCollection services, string connectionString,
        NotificationsCryptoOptions? crypto = null)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuditSaveChangesInterceptor>();
        services.AddDbContext<NotificationsDbContext>((sp, options) => options
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", NotificationsDbContext.Schema))
            .AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>()));

        services.AddSingleton(crypto ?? new NotificationsCryptoOptions());
        services.AddSingleton<IPayloadProtector, AesGcmPayloadProtector>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationTemplateRepository, NotificationTemplateRepository>();
        services.AddScoped<INotificationDeliveryRepository, NotificationDeliveryRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
