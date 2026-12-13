using Ilmi.Modules.UsersIdentity.Contracts.Dtos;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Family.Application.Common;

public static class FamilyErrors
{
    public static readonly Error Unauthenticated = Error.Unauthorized("auth.unauthenticated", "A valid session is required.");
    public static readonly Error GuardianNotAllowed = Error.Forbidden("family.guardian_not_allowed", "Only a Parent or an Adult can add a dependent.");

    public static Error AddDependentLocked(DateTime? until) =>
        Error.Locked("family.add_dependent_locked", until is null
            ? "Too many failed attempts. Adding a dependent is temporarily locked."
            : $"Too many failed attempts. Adding a dependent is locked until {until.Value:O}.");

    /// <summary>A failure reported by Users &amp; Identity, with the same code, message and HTTP meaning.</summary>
    public static Error FromUsers(UsersErrorDto e) => e.Kind switch
    {
        "Validation" => Error.Validation(e.Code, e.Message),
        "Conflict" => Error.Conflict(e.Code, e.Message),
        "Locked" => Error.Locked(e.Code, e.Message),
        "NotFound" => Error.NotFound(e.Code, e.Message),
        "Forbidden" => Error.Forbidden(e.Code, e.Message),
        "Unauthorized" => Error.Unauthorized(e.Code, e.Message),
        _ => Error.Failure(e.Code, e.Message)
    };
}

internal static class ValidationExtensions
{
    /// <summary>Returns null when valid; otherwise a single validation error carrying every message.</summary>
    public static async Task<Error?> CheckAsync<T>(this FluentValidation.IValidator<T> validator, T instance, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        return result.IsValid ? null
            : Error.Validation("validation.failed", string.Join(" ", result.Errors.Select(e => e.ErrorMessage).Distinct()));
    }
}
