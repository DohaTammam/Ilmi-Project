using Ilmi.Modules.Platform.Application.Abstractions;

namespace Ilmi.Modules.Platform.Infrastructure.ExternalServices;

/// <summary>
/// The default <see cref="IFileStorage"/> until an object store is chosen: every upload is refused (HTTP 503 at the caller), never
/// silently dropped. Replace it by registering another IFileStorage.
/// </summary>
public sealed class UnconfiguredFileStorage : IFileStorage
{
    public Task SaveAsync(string storagePath, Stream content, string contentType, CancellationToken ct) =>
        throw new ExternalIntegrationException("FileStorage", "No file storage is configured. Register an IFileStorage for the chosen object store.");
}
