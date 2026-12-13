using FluentValidation;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Application.Commands.Identity;
using Ilmi.Modules.UsersIdentity.Application.Common;
using Ilmi.Modules.UsersIdentity.Application.Dtos;
using Ilmi.Modules.UsersIdentity.Contracts.Dtos;
using Ilmi.Modules.UsersIdentity.Contracts.Services;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.UsersIdentity.Application.Services;

/// <summary>
/// Implements <see cref="IDependentAccounts"/> with the self-registration building blocks: the same form validator, the encrypted form
/// kept on the OTP challenge until the code is verified, the same provisioning and the same generated-password email. The differences
/// are the dependent rules (<see cref="RegistrationChecks.CheckDependentAsync"/>) and the Parent: it is the challenge's initiator, it
/// accepts the terms, and (through the audit interceptor, as the signed-in user) it is recorded as the creator.
/// </summary>
public sealed class DependentAccountService(
    IValidator<RequestRegistrationCommand> formValidator, IUserRepository users, RegistrationChecks checks, OtpService otp,
    IPayloadProtector protector, ExternalUserProvisioner provisioner, IUserAccountManager accounts, IPasswordGenerator generator,
    IIdentityEmailSender email, TimeProvider clock) : IDependentAccounts
{
    public async Task<DependentResultDto<DependentOtpSentDto>> RequestCreationAsync(Guid parentUserId, NewDependentDto form, CancellationToken ct = default)
    {
        if (await ParentCheckAsync(parentUserId, ct) is { } notAllowed) return Fail<DependentOtpSentDto>(notAllowed);
        var data = await ReadFormAsync(form, ct);
        if (data.IsFailure) return Fail<DependentOtpSentDto>(data.Error!);
        if (await checks.CheckDependentAsync(data.Value, ct) is { } rejected) return Fail<DependentOtpSentDto>(rejected);

        var issued = await otp.IssueAsync(OtpPurpose.DependentCreation, data.Value.Email, null, parentUserId,
            protector.Protect(RegistrationPayload.Serialize(data.Value)), ct);
        return issued.IsFailure ? Fail<DependentOtpSentDto>(issued.Error!) : new(new DependentOtpSentDto(issued.Value.ExpiresAt, issued.Value.ResendsRemaining), null);
    }

    public async Task<DependentResultDto<DependentCreatedDto>> CompleteCreationAsync(Guid parentUserId, string emailAddress, string code, CancellationToken ct = default)
    {
        if (await ParentCheckAsync(parentUserId, ct) is { } notAllowed) return Fail<DependentCreatedDto>(notAllowed);
        if (string.IsNullOrWhiteSpace(emailAddress) || string.IsNullOrWhiteSpace(code)) return Fail<DependentCreatedDto>(IdentityErrors.OtpInvalid);
        var verified = await otp.VerifyAsync(OtpPurpose.DependentCreation, emailAddress, code, ct);
        if (verified.IsFailure) return Fail<DependentCreatedDto>(verified.Error!);
        // A code started by another Parent is treated exactly like a wrong code.
        if (verified.Value.InitiatedByUserId != parentUserId || verified.Value.EncryptedPayload is null) return Fail<DependentCreatedDto>(IdentityErrors.OtpInvalid);

        RegistrationData? data;
        try { data = RegistrationPayload.Deserialize(protector.Unprotect(verified.Value.EncryptedPayload)); }
        catch (Exception) { return Fail<DependentCreatedDto>(IdentityErrors.OtpInvalid); }
        if (data is null) return Fail<DependentCreatedDto>(IdentityErrors.OtpInvalid);

        // UC013 step 6: the information and the age are validated again after the code (someone may have taken the email since).
        if (await checks.CheckDependentAsync(data, ct) is { } rejected) return Fail<DependentCreatedDto>(rejected);
        var created = await provisioner.CreateAsync(data, ct, termsAcceptedBy: parentUserId);
        if (created.IsFailure) return Fail<DependentCreatedDto>(created.Error!);

        // BR01: the dependent does not choose a password; it is generated and emailed (MSG003). Only its hash is stored.
        var password = generator.Generate();
        var saved = await accounts.CreateAsync(created.Value, password, ct);
        if (saved.IsFailure) return Fail<DependentCreatedDto>(saved.Error!);

        var emailed = true;
        try { await email.SendGeneratedPasswordAsync(created.Value.Email!, password, ct); }
        catch (ExternalIntegrationException) { emailed = false; }
        var user = created.Value;
        return new(new DependentCreatedDto(user.Id, user.Email!, user.FirstName, user.LastName, user.LifeStage!.Value.ToString(), emailed), null);
    }

    /// <summary>The Parent must be an existing External account that can sign in. Which Rules may add a dependent is Family's decision.</summary>
    private async Task<Error?> ParentCheckAsync(Guid parentUserId, CancellationToken ct)
    {
        var parent = await users.GetByIdAsync(parentUserId, UserIncludes.None, ct);
        return parent is { UserType: UserType.External, CanSignIn: true } ? null : IdentityErrors.ParentNotAllowed;
    }

    /// <summary>The same validation and normalisation as the self-registration form.</summary>
    private async Task<Result<RegistrationData>> ReadFormAsync(NewDependentDto f, CancellationToken ct)
    {
        Gender? gender = null;
        if (f.Gender is not null)
        {
            if (!Enum.TryParse<Gender>(f.Gender, ignoreCase: true, out var g) || !Enum.IsDefined(g))
                return Error.Validation("validation.failed", "The gender must be Male or Female.");
            gender = g;
        }
        var command = new RequestRegistrationCommand(f.FirstName, f.LastName, f.Email, f.MobileCountryId, f.MobileNationalNumber, f.DateOfBirth,
            gender, f.NewsletterOptIn, f.DisabilityTypeIds?.ToList(), f.Language, f.AcceptedTerms);
        if (await formValidator.CheckAsync(command, ct) is { } invalid) return invalid;

        Mapping.TryParseLanguage(f.Language, out var language);
        var country = await checks.ResolveCountryAsync(f.MobileCountryId, f.MobileNationalNumber, ct);
        if (country.IsFailure) return country.Error!;
        return new RegistrationData(f.FirstName.Trim(), f.LastName.Trim(), f.Email.Trim(), f.MobileCountryId, country.Value.CallingCode,
            f.MobileNationalNumber, f.DateOfBirth, gender, f.NewsletterOptIn, (f.DisabilityTypeIds ?? []).Distinct().ToList(), language,
            clock.GetUtcNow().UtcDateTime);
    }

    private static DependentResultDto<T> Fail<T>(Error error) where T : class =>
        new(null, new UsersErrorDto(error.Code, error.Message, error.Type.ToString()));
}
