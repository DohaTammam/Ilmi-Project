using Ilmi.Modules.UsersIdentity.Contracts.Dtos;

namespace Ilmi.Modules.UsersIdentity.Contracts.Services;

/// <summary>
/// Creates dependent accounts for the Family module (UC013). Family decides WHO may add a dependent and links the account; this module
/// owns HOW the account is made: email verification, the account itself and the generated password.
/// <list type="bullet">
/// <item>Ages: Child or Teen only (6 to 16 completed years).</item>
/// <item>The mobile number may be shared with other accounts (BR05); the email must be unused.</item>
/// <item>The account is Active at once and can sign in (BR02); the password is generated and emailed (BR01, MSG003).</item>
/// <item>The Parent accepts the terms (terms_accepted_by_user_id) and is recorded as the creator.</item>
/// </list>
/// </summary>
public interface IDependentAccounts
{
    /// <summary>Checks the form and emails a one-time code (purpose DependentCreation) to the dependent's address.</summary>
    Task<DependentResultDto<DependentOtpSentDto>> RequestCreationAsync(Guid parentUserId, NewDependentDto form, CancellationToken ct = default);

    /// <summary>
    /// Verifies the code the Parent typed, checks the form again and creates the account. A code issued for another Parent is refused
    /// like a wrong code (<c>otp.invalid_or_expired</c>).
    /// </summary>
    Task<DependentResultDto<DependentCreatedDto>> CompleteCreationAsync(Guid parentUserId, string email, string code, CancellationToken ct = default);
}
