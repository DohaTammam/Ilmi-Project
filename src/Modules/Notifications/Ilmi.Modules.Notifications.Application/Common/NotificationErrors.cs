using FluentValidation;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Notifications.Application.Common;

public static class NotificationErrors
{
    public static readonly Error Unauthenticated = Error.Unauthorized("auth.unauthenticated", "A valid session is required.");
    /// <summary>Also returned for another user's or a deleted notification, so the API never reveals that it exists.</summary>
    public static readonly Error NotFound = Error.NotFound("notification.not_found", "The notification does not exist.");

    public static Error ValidationFailed(FluentValidation.Results.ValidationResult result) =>
        Error.Validation("validation.failed", string.Join(" ", result.Errors.Select(e => e.ErrorMessage).Distinct()));
}

internal static class ValidationExtensions
{
    /// <summary>Returns null when valid; otherwise a single validation error carrying every message.</summary>
    public static async Task<Error?> CheckAsync<T>(this IValidator<T> validator, T instance, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        return result.IsValid ? null : NotificationErrors.ValidationFailed(result);
    }
}
