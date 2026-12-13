using FluentValidation;
using Ilmi.Modules.Platform.Application.Services;
using Ilmi.Modules.Platform.Contracts.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ilmi.Modules.Platform.Application;

public static class DependencyInjection
{
    /// <summary>Registers the handlers, validators and the application-level public Contracts of the Platform module.</summary>
    public static IServiceCollection AddPlatformApplication(this IServiceCollection services, AttachmentUploadOptions? uploads = null)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(uploads ?? new AttachmentUploadOptions());
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, ServiceLifetime.Scoped, includeInternalTypes: true);

        // command / query handlers
        foreach (var type in typeof(DependencyInjection).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false }))
            foreach (var i in type.GetInterfaces().Where(i => i.IsGenericType &&
                         (i.GetGenericTypeDefinition() == typeof(SharedKernel.Application.ICommandHandler<,>) ||
                          i.GetGenericTypeDefinition() == typeof(SharedKernel.Application.IQueryHandler<,>))))
                services.AddScoped(i, type);

        // public Contracts (for Support and any future module that links files)
        services.AddScoped<IAttachmentDirectory, AttachmentDirectoryService>();
        return services;
    }
}
