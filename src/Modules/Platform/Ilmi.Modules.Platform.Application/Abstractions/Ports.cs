using Ilmi.Modules.Platform.Domain.Entities;

namespace Ilmi.Modules.Platform.Application.Abstractions;

/// <summary>Read access to platform.country_calling_codes for the country dropdown.</summary>
public interface ICountryRepository
{
    /// <summary>Active countries only, in display order (sort_order).</summary>
    Task<IReadOnlyList<CountryCallingCode>> GetActiveAsync(CancellationToken ct);
}

/// <summary>platform.system_settings. Settings are created by the seed only; their values change through tracked entities + unit of work.</summary>
public interface ISettingRepository
{
    /// <summary>All settings, read-only.</summary>
    Task<IReadOnlyList<SystemSetting>> GetAllAsync(CancellationToken ct);
    /// <summary>Tracked.</summary>
    Task<SystemSetting?> GetAsync(string key, CancellationToken ct);
}

/// <summary>The signed-in user of the request, if any (from the Users &amp; Identity session).</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
}

/// <summary>platform.attachments. Rows are added once; the only later change is the soft delete (tracked entity + unit of work).</summary>
public interface IAttachmentRepository
{
    void Add(Attachment attachment);
    /// <summary>Tracked, including soft-deleted rows.</summary>
    Task<Attachment?> GetAsync(Guid id, CancellationToken ct);
}

/// <summary>Object storage for uploaded files. Implementations never log file contents.</summary>
public interface IFileStorage
{
    /// <exception cref="ExternalIntegrationException">No storage is configured.</exception>
    Task SaveAsync(string storagePath, Stream content, string contentType, CancellationToken ct);
}

/// <summary>The only way the Platform use cases commit.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>An external integration (here: file storage) is not configured or failed. Never a silent success.</summary>
public sealed class ExternalIntegrationException(string integration, string message, Exception? cause = null) : Exception(message, cause)
{
    public string Integration { get; } = integration;
}
