namespace Ilmi.Modules.UsersIdentity.Contracts.Dtos;

/// <summary>
/// The Add Dependent form (UC013): the same fields as self-registration. The Parent accepts the terms for the dependent.
/// </summary>
/// <param name="Gender">Male | Female, or null.</param>
/// <param name="Language">"ar" or "en".</param>
public sealed record NewDependentDto(
    string FirstName, string LastName, string Email, short MobileCountryId, string MobileNationalNumber, DateOnly DateOfBirth,
    string? Gender, bool NewsletterOptIn, IReadOnlyList<short>? DisabilityTypeIds, string Language, bool AcceptedTerms);

/// <summary>A failure reported by Users &amp; Identity to another module.</summary>
/// <param name="Kind">Validation | Conflict | Locked | NotFound | Forbidden: how the caller should map it to HTTP.</param>
public sealed record UsersErrorDto(string Code, string Message, string Kind);

/// <summary>The code was sent to the dependent's email.</summary>
public sealed record DependentOtpSentDto(DateTime ExpiresAt, int ResendsRemaining);

/// <param name="LifeStage">Child | Teen.</param>
/// <param name="PasswordEmailed">False when email delivery is not configured: the account exists but the password email was not sent.</param>
public sealed record DependentCreatedDto(Guid UserId, string Email, string FirstName, string LastName, string LifeStage, bool PasswordEmailed);

/// <summary>Exactly one of the two is set.</summary>
public sealed record DependentResultDto<T>(T? Value, UsersErrorDto? Error) where T : class
{
    public bool Succeeded => Error is null;
}
