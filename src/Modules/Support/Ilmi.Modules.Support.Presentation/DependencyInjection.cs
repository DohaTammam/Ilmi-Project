using Ilmi.Modules.Support.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.Support.Presentation;

public static class DependencyInjection
{
    /// <summary>
    /// Controllers and the current-user adapter of the Support module. Add the Application and Infrastructure registrations too.
    /// The session authentication scheme itself is registered by Users &amp; Identity.
    /// </summary>
    public static IServiceCollection AddSupportPresentation(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddControllers().AddApplicationPart(typeof(DependencyInjection).Assembly);
        return services;
    }
}
