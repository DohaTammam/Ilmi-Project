namespace Ilmi.Modules.UsersIdentity.Domain.Rules;

/// <summary>Codes of the five business Rules (seed data, PascalCase like the C# names). A Rule is NOT a UserType and NOT a security role.</summary>
public static class RuleCodes
{
    public const string Child = "Child";
    public const string Teen = "Teen";
    public const string Adult = "Adult";
    public const string Parent = "Parent";
    public const string RegistrationOfficer = "RegistrationOfficer";
}

/// <summary>Seed ids of the Rules lookup (stable, referenced by migrations).</summary>
public static class RuleIds
{
    public const short Child = 1, Teen = 2, Adult = 3, Parent = 4, RegistrationOfficer = 5;

    public static short ForLifeStage(Enums.LifeStage stage) => stage switch
    {
        Enums.LifeStage.Child => Child,
        Enums.LifeStage.Teen => Teen,
        _ => Adult
    };
}
