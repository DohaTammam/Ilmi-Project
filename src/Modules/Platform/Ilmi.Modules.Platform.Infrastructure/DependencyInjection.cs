using Ilmi.Modules.Platform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ilmi.Modules.Platform.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers PlatformDbContext on the <c>platform</c> schema. The connection string comes from the host; migrations are never applied automatically.</summary>
    public static IServiceCollection AddPlatformInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuditSaveChangesInterceptor>();
        services.AddDbContext<PlatformDbContext>((sp, options) => options
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", PlatformDbContext.Schema))
            .AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>()));
        services.AddScoped<Ilmi.Modules.Platform.Contracts.Services.ICountryDirectory, CountryDirectory>();
        services.AddScoped<Ilmi.Modules.Platform.Contracts.Services.ISettingsDirectory, SettingsDirectory>();
        services.AddScoped<Ilmi.Modules.Platform.Application.Abstractions.ICountryRepository, CountryRepository>();
        services.AddScoped<Ilmi.Modules.Platform.Application.Abstractions.IAttachmentRepository, AttachmentRepository>();
        services.AddScoped<Ilmi.Modules.Platform.Application.Abstractions.ISettingRepository, SettingRepository>();
        services.AddScoped<Ilmi.Modules.Platform.Application.Abstractions.IUnitOfWork, UnitOfWork>();
        // No object store is chosen yet: uploads are refused until another IFileStorage is registered.
        services.TryAddSingleton<Ilmi.Modules.Platform.Application.Abstractions.IFileStorage, ExternalServices.UnconfiguredFileStorage>();
        return services;
    }
}
