using System.Security.Claims;
using Ilmi.Modules.Platform.Application.Abstractions;
using Microsoft.AspNetCore.Http;

namespace Ilmi.Modules.Platform.Presentation;

public static class PlatformAuthentication
{
    /// <summary>
    /// The session scheme registered by Users &amp; Identity (<c>SessionAuthentication.Scheme</c>). Platform cannot reference that module's
    /// Presentation, so the name is repeated here; a test in Ilmi.Modules.Platform.Tests fails if the two ever differ.
    /// </summary>
    public const string SessionScheme = "IlmiSession";
}

/// <summary>The signed-in user of the current HTTP request, or null for a guest.</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
