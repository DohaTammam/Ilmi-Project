using Ilmi.Modules.Notifications.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.Notifications.Presentation;

public static class DependencyInjection
{
    /// <summary>
    /// Controllers and the current-user adapter of the Notifications module. Add the Application and Infrastructure registrations too.
    /// The session authentication scheme itself is registered by Users &amp; Identity.
    /// </summary>
    public static IServiceCollection AddNotificationsPresentation(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddControllers().AddApplicationPart(typeof(DependencyInjection).Assembly);
        return services;
    }
}
