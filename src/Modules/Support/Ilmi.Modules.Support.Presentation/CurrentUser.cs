using System.Security.Claims;
using Ilmi.Modules.Support.Application.Abstractions;
using Microsoft.AspNetCore.Http;

namespace Ilmi.Modules.Support.Presentation;

public static class SupportAuthentication
{
    /// <summary>
    /// The session scheme registered by Users &amp; Identity (<c>SessionAuthentication.Scheme</c>). Support cannot reference that module's
    /// Presentation, so the name is repeated here; a test in Ilmi.Modules.Support.Tests fails if the two ever differ.
    /// </summary>
    public const string SessionScheme = "IlmiSession";
}

/// <summary>The signed-in user of the current HTTP request, or null for a guest (or a request without a valid session).</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
