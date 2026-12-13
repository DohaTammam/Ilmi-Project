using FluentValidation;
using Ilmi.Modules.Family.Application.Abstractions;
using Ilmi.Modules.Family.Application.Common;
using Ilmi.Modules.Family.Application.Dtos;
using Ilmi.Modules.Family.Application.Queries.Family;
using Ilmi.Modules.Family.Domain.Entities;
using Ilmi.Modules.Family.Domain.Enums;
using Ilmi.Modules.Notifications.Contracts.Dtos;
using Ilmi.Modules.Notifications.Contracts.Services;
using Ilmi.Modules.UsersIdentity.Contracts.Dtos;
using Ilmi.Modules.UsersIdentity.Contracts.Services;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Family.Application.Commands.Dependents;

// ============================================================ Add Dependent (UC013), step 1: the form -> a code to the dependent's email
/// <summary>
/// The same fields as self-registration; the Parent accepts the terms for the dependent. The form rules (names, email, mobile, age
/// Child/Teen, unused email; the mobile may be shared, BR05) are applied by Users &amp; Identity, which owns accounts.
/// </summary>
public sealed record RequestAddDependentCommand(
    string FirstName, string LastName, string Email, short MobileCountryId, string MobileNationalNumber, DateOnly DateOfBirth,
    string? Gender, bool NewsletterOptIn, List<short>? DisabilityTypeIds, string Language, bool AcceptedTerms) : ICommand<AddDependentCodeSentDto>;

public sealed class RequestAddDependentValidator : AbstractValidator<RequestAddDependentCommand>
{
    public RequestAddDependentValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("The dependent's email is required.");
        RuleFor(x => x.AcceptedTerms).Equal(true).WithMessage("The terms and conditions must be accepted.");
    }
}

public sealed class RequestAddDependentHandler(
    IValidator<RequestAddDependentCommand> validator, ICurrentUser current, GuardianPolicy guardians, IAddDependentLockout lockout,
    IDependentAccounts dependents) : ICommandHandler<RequestAddDependentCommand, AddDependentCodeSentDto>
{
    public async Task<Result<AddDependentCodeSentDto>> HandleAsync(RequestAddDependentCommand c, CancellationToken ct)
    {
        if (await validator.CheckAsync(c, ct) is { } invalid) return invalid;
        if (current.UserId is not { } parentId) return FamilyErrors.Unauthenticated;
        if (await guardians.CheckAsync(parentId, ct) is { } notAllowed) return notAllowed;
        var lockStatus = await lockout.GetStatusAsync(parentId, ct);
        if (lockStatus.IsLocked) return FamilyErrors.AddDependentLocked(lockStatus.LockedUntil);

        var sent = await dependents.RequestCreationAsync(parentId, new NewDependentDto(c.FirstName, c.LastName, c.Email, c.MobileCountryId,
            c.MobileNationalNumber, c.DateOfBirth, c.Gender, c.NewsletterOptIn, c.DisabilityTypeIds, c.Language, c.AcceptedTerms), ct);
        return sent.Error is { } error ? FamilyErrors.FromUsers(error) : new AddDependentCodeSentDto(sent.Value!.ExpiresAt, sent.Value.ResendsRemaining);
    }
}

// ============================================================ step 2: the code -> account, link, Parent Rule, MSG003, updated family
public sealed record VerifyAddDependentCommand(string Email, string Code) : ICommand<DependentAddedDto>
{
    // The default record ToString prints every property. ASP.NET logs action arguments with it at Trace level, so secrets are redacted here.
    public override string ToString() => $"VerifyAddDependentCommand {{ Email = {Email}, Code = *** }}";
}

public sealed class VerifyAddDependentValidator : AbstractValidator<VerifyAddDependentCommand>
{
    public VerifyAddDependentValidator()
    {
        RuleFor(x => x.Email).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(10);
    }
}

/// <summary>
/// Saves in this order, each step in its own module: the account (Users &amp; Identity), the family link (Family), then the Parent Rule
/// (Users &amp; Identity, idempotent). A wrong or expired code counts as a failed Add Dependent attempt for the Parent; success resets the
/// counter (the threshold is the open decision Q21: until it is set, failures are counted but never lock).
/// </summary>
public sealed class VerifyAddDependentHandler(
    IValidator<VerifyAddDependentCommand> validator, ICurrentUser current, GuardianPolicy guardians, IAddDependentLockout lockout,
    IDependentAccounts dependents, IFamilyLinkRepository links, IUnitOfWork uow, IUserRuleService rules, INotificationPublisher notifications,
    FamilyReader family, TimeProvider clock) : ICommandHandler<VerifyAddDependentCommand, DependentAddedDto>
{
    private const string WrongCode = "otp.invalid_or_expired";

    public async Task<Result<DependentAddedDto>> HandleAsync(VerifyAddDependentCommand c, CancellationToken ct)
    {
        if (await validator.CheckAsync(c, ct) is { } invalid) return invalid;
        if (current.UserId is not { } parentId) return FamilyErrors.Unauthenticated;
        if (await guardians.CheckAsync(parentId, ct) is { } notAllowed) return notAllowed;
        var lockStatus = await lockout.GetStatusAsync(parentId, ct);
        if (lockStatus.IsLocked) return FamilyErrors.AddDependentLocked(lockStatus.LockedUntil);

        var created = await dependents.CompleteCreationAsync(parentId, c.Email, c.Code, ct);
        if (created.Error is { } error)
        {
            if (error.Code == WrongCode)
            {
                var after = await lockout.RegisterFailedAttemptAsync(parentId, ct);
                if (after.IsLocked) return FamilyErrors.AddDependentLocked(after.LockedUntil);
            }
            return FamilyErrors.FromUsers(error);
        }
        await lockout.ResetAsync(parentId, ct);
        var dependent = created.Value!;

        var link = FamilyLink.Create(parentId, dependent.UserId, LinkMethod.Created, clock.GetUtcNow().UtcDateTime, parentId);
        links.Add(link);
        await uow.SaveChangesAsync(ct);
        await rules.MarkAsParentAsync(parentId, link.Id, parentId, ct);           // Adult -> Parent; no change when already a Parent

        // MSG003 in the dependent's notification centre. The password email itself was sent by Users & Identity (BR01); the in-app copy
        // never carries the password.
        await notifications.PublishAsync(new NotificationRequestDto("MSG003", dependent.UserId, null, null,
            new Dictionary<string, string> { ["User_Name"] = $"{dependent.FirstName} {dependent.LastName}", ["User_Email"] = dependent.Email }), ct);

        return new DependentAddedDto("INF006", dependent.UserId, dependent.PasswordEmailed, await family.ReadAsync(parentId, ct));
    }
}
