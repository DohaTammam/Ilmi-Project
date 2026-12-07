using FluentValidation;
using Ilmi.Modules.Notifications.Application.Services;
using Ilmi.Modules.Notifications.Contracts.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ilmi.Modules.Notifications.Application;

public static class DependencyInjection
{
    /// <summary>Registers the handlers, validators and the public Contracts of the Notifications module.</summary>
    public static IServiceCollection AddNotificationsApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, ServiceLifetime.Scoped, includeInternalTypes: true);

        // command / query handlers
        foreach (var type in typeof(DependencyInjection).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false }))
            foreach (var i in type.GetInterfaces().Where(i => i.IsGenericType &&
                         (i.GetGenericTypeDefinition() == typeof(SharedKernel.Application.ICommandHandler<,>) ||
                          i.GetGenericTypeDefinition() == typeof(SharedKernel.Application.IQueryHandler<,>))))
                services.AddScoped(i, type);

        // public Contracts (for Users & Identity, Family and other modules)
        services.AddScoped<INotificationPublisher, NotificationPublisher>();
        return services;
    }
}
