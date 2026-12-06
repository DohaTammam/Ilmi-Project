using FluentValidation;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Support.Application.Common;

public static class SupportErrors
{
    public static readonly Error UnknownTicketType = Error.Validation("support.unknown_ticket_type", "The type of inquiry is unknown or not available.");
    public static readonly Error UnknownCountry = Error.Validation("support.unknown_country", "The country is unknown or not available.");
    public static readonly Error MobileLengthInvalid = Error.Validation("support.mobile_length_invalid", "The mobile number length is not valid for the selected country.");

    public static Error ValidationFailed(FluentValidation.Results.ValidationResult result) =>
        Error.Validation("validation.failed", string.Join(" ", result.Errors.Select(e => e.ErrorMessage).Distinct()));
}

internal static class ValidationExtensions
{
    /// <summary>Returns null when valid; otherwise a single validation error carrying every message.</summary>
    public static async Task<Error?> CheckAsync<T>(this IValidator<T> validator, T instance, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        return result.IsValid ? null : SupportErrors.ValidationFailed(result);
    }
}
