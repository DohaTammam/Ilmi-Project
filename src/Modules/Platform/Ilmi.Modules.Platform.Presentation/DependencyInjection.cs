using Ilmi.Modules.Platform.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.Platform.Presentation;

public static class DependencyInjection
{
    /// <summary>
    /// Controllers, the current-user adapter and the 503 mapping of the Platform module. Add the Application and Infrastructure
    /// registrations too. The session authentication scheme itself is registered by Users &amp; Identity.
    /// </summary>
    public static IServiceCollection AddPlatformPresentation(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddProblemDetails();
        services.AddExceptionHandler<IntegrationExceptionHandler>();
        services.AddControllers().AddApplicationPart(typeof(DependencyInjection).Assembly);
        return services;
    }
}
