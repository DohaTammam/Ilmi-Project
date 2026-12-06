using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.Platform.Presentation;

public static class DependencyInjection
{
    /// <summary>Controllers of the Platform module. Add the Application and Infrastructure registrations too.</summary>
    public static IServiceCollection AddPlatformPresentation(this IServiceCollection services)
    {
        services.AddControllers().AddApplicationPart(typeof(DependencyInjection).Assembly);
        return services;
    }
}
