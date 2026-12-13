using FluentValidation;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Cms.Application.Common;

public static class CmsErrors
{
    public static readonly Error PageNotFound = Error.NotFound("cms.page_not_found", "The page does not exist or is not published.");
    public static readonly Error ExhibitionNotFound = Error.NotFound("cms.exhibition_not_found", "The exhibition does not exist or is not published.");
    public static readonly Error UpdateNotFound = Error.NotFound("cms.update_not_found", "The update does not exist or is not published.");

    public static Error ValidationFailed(FluentValidation.Results.ValidationResult result) =>
        Error.Validation("validation.failed", string.Join(" ", result.Errors.Select(e => e.ErrorMessage).Distinct()));
}

internal static class ValidationExtensions
{
    /// <summary>Returns null when valid; otherwise a single validation error carrying every message.</summary>
    public static async Task<Error?> CheckAsync<T>(this IValidator<T> validator, T instance, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        return result.IsValid ? null : CmsErrors.ValidationFailed(result);
    }
}
