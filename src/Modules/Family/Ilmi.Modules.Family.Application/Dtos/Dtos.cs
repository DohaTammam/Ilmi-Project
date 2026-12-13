namespace Ilmi.Modules.Family.Application.Dtos;

/// <summary>The code was sent to the dependent's email (UC013 step 4).</summary>
public sealed record AddDependentCodeSentDto(DateTime ExpiresAt, int ResendsRemaining);

/// <summary>
/// One dependent in the guardian's family list. The dependent's QR code is not included: it is visible only to its holder (BR04).
/// </summary>
/// <param name="LifeStage">Child | Teen | Adult (a dependent can grow up while linked).</param>
/// <param name="LinkMethod">Created | QrScan | ManualCode.</param>
public sealed record DependentDto(Guid UserId, string FirstName, string LastName, string? LifeStage, string AccountStatus, string LinkMethod, DateTime LinkedAt);

/// <summary>The caller's family as a guardian, oldest link first.</summary>
public sealed record FamilyDto(IReadOnlyList<DependentDto> Dependents);

/// <summary>
/// UC013 steps 7-9: the account was created. <c>MessageCode</c> is INF006 (the app shows its text); <c>Family</c> is the updated list.
/// <c>PasswordEmailed</c> is false only when email delivery is not configured (the account exists, MSG003 was not sent).
/// </summary>
public sealed record DependentAddedDto(string MessageCode, Guid DependentUserId, bool PasswordEmailed, FamilyDto Family);
