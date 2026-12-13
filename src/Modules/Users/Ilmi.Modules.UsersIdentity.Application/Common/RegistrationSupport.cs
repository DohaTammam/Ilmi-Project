using System.Text.Json;
using Ilmi.Modules.Platform.Contracts.Dtos;
using Ilmi.Modules.Platform.Contracts.Services;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Domain.Entities;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Domain.ValueObjects;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.UsersIdentity.Application.Common;

/// <summary>Database index names the application reacts to (the Infrastructure configuration uses the same constants).</summary>
public static class ConstraintNames
{
    public const string UniqueNormalizedEmail = "ux_users_normalized_email";
    /// <summary>
    /// Former unique index on mobile_e164. Since BR05 (dependents may share a mobile number) the index is not unique; self-registration
    /// still refuses a mobile number in use, in the application (<see cref="RegistrationChecks.CheckAsync"/>).
    /// </summary>
    public const string UniqueMobile = "ux_external_user_profiles_mobile_e164";
    public const string UniqueQrCode = "ux_external_user_profiles_qr_code";
    /// <summary>Unique index on the normalized user name (the user name is the email address).</summary>
    public const string UniqueUserName = "ux_users_normalized_user_name";
}

/// <summary>The registration form, kept encrypted on the OTP challenge until the email is verified.</summary>
public sealed record RegistrationData(
    string FirstName, string LastName, string Email, short MobileCountryId, string MobileCallingCode, string MobileNationalNumber,
    DateOnly DateOfBirth, Gender? Gender, bool NewsletterOptIn,
    List<short> DisabilityTypeIds, Language Language, DateTime TermsAcceptedAt);

public static class RegistrationPayload
{
    public static byte[] Serialize(RegistrationData data) => JsonSerializer.SerializeToUtf8Bytes(data);
    public static RegistrationData? Deserialize(byte[] json) => JsonSerializer.Deserialize<RegistrationData>(json);
}

/// <summary>Rules shared by every way of registering: age, known country, unique email, unique mobile, known lookups.</summary>
public sealed class RegistrationChecks(IUserRepository users, ICountryDirectory countries, TimeProvider clock, IdentitySecurityOptions options)
{
    public DateOnly Today => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

    /// <summary>The country must exist and be active, and the national number must have a length allowed for it.</summary>
    public async Task<Result<CountryCallingCodeDto>> ResolveCountryAsync(short countryId, string nationalNumber, CancellationToken ct)
    {
        var country = await countries.FindAsync(countryId, ct);
        if (country is null || !country.IsActive) return IdentityErrors.UnknownCountry;
        if (nationalNumber.Length < country.MinLength || nationalNumber.Length > country.MaxLength) return IdentityErrors.MobileLengthInvalid;
        return country;
    }

    public async Task<Error?> CheckAsync(RegistrationData d, CancellationToken ct)
    {
        if (AgeBands.AgeInYears(d.DateOfBirth, Today) < options.SelfRegistrationMinimumAge) return IdentityErrors.UnderMinimumAge;
        if (await users.EmailExistsAsync(EmailAddress.Normalize(d.Email), ct)) return IdentityErrors.EmailTaken;
        // One account per mobile number (children included): compared as the full international number.
        if (await users.MobileInUseAsync(d.MobileCallingCode + d.MobileNationalNumber, ct)) return IdentityErrors.MobileTaken;
        if (d.DisabilityTypeIds.Count > 0)
        {
            var known = (await users.GetDisabilityTypesAsync(ct)).Where(t => t.IsActive).Select(t => t.Id).ToHashSet();
            if (d.DisabilityTypeIds.Any(id => !known.Contains(id))) return IdentityErrors.UnknownDisabilityType;
        }
        return null;
    }

    /// <summary>
    /// The rules for a dependent created by a Parent (UC013): Child or Teen only, unused email, known lookups. The mobile number may be
    /// shared with other accounts (BR05), so it is not checked for uniqueness.
    /// </summary>
    public async Task<Error?> CheckDependentAsync(RegistrationData d, CancellationToken ct)
    {
        if (AgeBands.Classify(d.DateOfBirth, Today) is not (LifeStage.Child or LifeStage.Teen)) return IdentityErrors.DependentAgeInvalid;
        if (await users.EmailExistsAsync(EmailAddress.Normalize(d.Email), ct)) return IdentityErrors.EmailTaken;
        if (d.DisabilityTypeIds.Count > 0)
        {
            var known = (await users.GetDisabilityTypesAsync(ct)).Where(t => t.IsActive).Select(t => t.Id).ToHashSet();
            if (d.DisabilityTypeIds.Any(id => !known.Contains(id))) return IdentityErrors.UnknownDisabilityType;
        }
        return null;
    }
}

/// <summary>Builds the External user, its profile, settings, Rule and declared needs, with a unique QR code. Does not save: the account manager creates it.</summary>
public sealed class ExternalUserProvisioner(IUserRepository users, RegistrationChecks checks, TimeProvider clock, IdentitySecurityOptions options)
{
    /// <param name="termsAcceptedBy">The Parent who accepted the terms for a dependent; null when the user accepted them themself.</param>
    public async Task<Result<User>> CreateAsync(RegistrationData d, CancellationToken ct, Guid? termsAcceptedBy = null)
    {
        string? qr = null;
        for (var attempt = 0; attempt < 5 && qr is null; attempt++)
        {
            var candidate = QrCode.Generate();
            if (!await users.QrCodeExistsAsync(candidate, ct)) qr = candidate;
        }
        if (qr is null) return Error.Failure("registration.qr_code_unavailable", "A QR code could not be generated. Try again.");

        var now = clock.GetUtcNow().UtcDateTime;
        var created = User.CreateExternal(new NewExternalUser(d.FirstName, d.LastName, d.Email, d.MobileCountryId, d.MobileCallingCode,
            d.MobileNationalNumber, d.DateOfBirth, d.Gender, d.NewsletterOptIn, qr, null, options.TermsVersion,
            d.TermsAcceptedAt, d.Language, termsAcceptedBy), checks.Today, now);
        if (created.IsFailure) return created.Error!;

        var needs = created.Value.ReplaceAccessibilityNeeds(d.DisabilityTypeIds, now);
        if (needs.IsFailure) return needs.Error!;
        return created.Value;
    }

    /// <summary>Maps a unique-index violation raised while saving to the matching business error.</summary>
    public static Error MapUniqueViolation(UniqueConstraintViolationException ex) =>
        ex.ConstraintName.Contains(ConstraintNames.UniqueNormalizedEmail, StringComparison.OrdinalIgnoreCase)
            || ex.ConstraintName.Contains(ConstraintNames.UniqueUserName, StringComparison.OrdinalIgnoreCase) ? IdentityErrors.EmailTaken
        : ex.ConstraintName.Contains(ConstraintNames.UniqueMobile, StringComparison.OrdinalIgnoreCase) ? IdentityErrors.MobileTaken
        : Error.Conflict("registration.conflict", "The account could not be created because of a conflict. Try again.");
}
