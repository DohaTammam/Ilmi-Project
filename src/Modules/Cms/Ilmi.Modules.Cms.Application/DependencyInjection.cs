using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ilmi.Modules.Cms.Application;

public static class DependencyInjection
{
    /// <summary>Registers the handlers and validators of the Cms module.</summary>
    public static IServiceCollection AddCmsApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, ServiceLifetime.Scoped, includeInternalTypes: true);

        // command / query handlers
        foreach (var type in typeof(DependencyInjection).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false }))
            foreach (var i in type.GetInterfaces().Where(i => i.IsGenericType &&
                         (i.GetGenericTypeDefinition() == typeof(SharedKernel.Application.ICommandHandler<,>) ||
                          i.GetGenericTypeDefinition() == typeof(SharedKernel.Application.IQueryHandler<,>))))
                services.AddScoped(i, type);
        return services;
    }
}
