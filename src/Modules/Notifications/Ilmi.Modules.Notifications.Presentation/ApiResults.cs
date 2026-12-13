using System.Security.Claims;
using Ilmi.Modules.Notifications.Application.Abstractions;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ilmi.Modules.Notifications.Presentation;

/// <summary>Maps application results to HTTP. Failures become RFC 7807 problem details carrying a stable <c>code</c> (same mapping as every module).</summary>
public static class ApiResults
{
    public static IActionResult ToActionResult<T>(this Result<T> result, ControllerBase c) =>
        result.IsSuccess ? c.Ok(result.Value) : Problem(result.Error!, c);

    public static IActionResult ToNoContent(this Result<Unit> result, ControllerBase c) =>
        result.IsSuccess ? c.NoContent() : Problem(result.Error!, c);

    private static IActionResult Problem(Error error, ControllerBase c)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.Locked => StatusCodes.Status423Locked,
            _ => StatusCodes.Status400BadRequest
        };
        var problem = new ProblemDetails { Status = status, Title = error.Code, Detail = error.Message };
        problem.Extensions["code"] = error.Code;
        return new ObjectResult(problem) { StatusCode = status };
    }
}

public static class NotificationsAuthentication
{
    /// <summary>
    /// The session scheme registered by Users &amp; Identity (<c>SessionAuthentication.Scheme</c>). Notifications cannot reference that
    /// module's Presentation, so the name is repeated here; a test in Ilmi.Modules.Notifications.Tests fails if the two ever differ.
    /// </summary>
    public const string SessionScheme = "IlmiSession";
}

/// <summary>The signed-in user of the current HTTP request.</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
