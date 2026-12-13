using FluentValidation;
using Ilmi.Modules.Family.Application.Common;
using Ilmi.Modules.Family.Application.Queries.Family;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ilmi.Modules.Family.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the handlers, validators and services of the Family module. It uses the Contracts of Users &amp; Identity
    /// (IUserDirectory, IDependentAccounts, IUserRuleService, IAddDependentLockout) and Notifications (INotificationPublisher).
    /// </summary>
    public static IServiceCollection AddFamilyApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, ServiceLifetime.Scoped, includeInternalTypes: true);

        // command / query handlers
        foreach (var type in typeof(DependencyInjection).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false }))
            foreach (var i in type.GetInterfaces().Where(i => i.IsGenericType &&
                         (i.GetGenericTypeDefinition() == typeof(SharedKernel.Application.ICommandHandler<,>) ||
                          i.GetGenericTypeDefinition() == typeof(SharedKernel.Application.IQueryHandler<,>))))
                services.AddScoped(i, type);

        services.AddScoped<GuardianPolicy>();
        services.AddScoped<FamilyReader>();
        return services;
    }
}
