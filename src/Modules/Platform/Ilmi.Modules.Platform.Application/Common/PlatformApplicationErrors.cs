using FluentValidation;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Application.Common;

public static class PlatformApplicationErrors
{
    public static readonly Error Unauthenticated = Error.Unauthorized("auth.unauthenticated", "A valid session is required.");
    public static readonly Error SettingNotFound = Error.NotFound("setting.not_found", "No setting has this key.");
    /// <summary>Also returned for another user's attachment, so the API never reveals that it exists.</summary>
    public static readonly Error AttachmentNotFound = Error.NotFound("attachment.not_found", "The attachment does not exist.");
    public static readonly Error AttachmentTypeNotAllowed = Error.Validation("attachment.type_not_allowed", "This file type is not allowed.");
    public static readonly Error AttachmentTooLarge = Error.Validation("attachment.too_large", "The file is larger than the allowed size.");

    public static Error ValidationFailed(FluentValidation.Results.ValidationResult result) =>
        Error.Validation("validation.failed", string.Join(" ", result.Errors.Select(e => e.ErrorMessage).Distinct()));
}

internal static class ValidationExtensions
{
    /// <summary>Returns null when valid; otherwise a single validation error carrying every message.</summary>
    public static async Task<Error?> CheckAsync<T>(this IValidator<T> validator, T instance, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        return result.IsValid ? null : PlatformApplicationErrors.ValidationFailed(result);
    }
}
