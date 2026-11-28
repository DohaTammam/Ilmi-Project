using Ilmi.Modules.UsersIdentity.Domain.Enums;
namespace Ilmi.Modules.UsersIdentity.Domain.Entities;

/// <summary>Lookup of declared special needs (SRS DDL02). Not related to Frontend accessibility modes.</summary>
public sealed class DisabilityType
{
    private DisabilityType() { }

    public DisabilityType(short id, string code, string nameEn, string nameAr, short sortOrder, bool isActive = true)
    {
        Id = id; Code = code; NameEn = nameEn; NameAr = nameAr; SortOrder = sortOrder; IsActive = isActive;
    }

    public short Id { get; private set; }
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public short SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;
}

public sealed class Avatar
{
    private Avatar() { }

    public short Id { get; private set; }
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    /// <summary>Arabic avatar names are not provided by the requirements (open question).</summary>
    public string? NameAr { get; private set; }
    public string ImageKey { get; private set; } = "";
    public short SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;
}

/// <summary>The five business Rules: Child, Teen, Adult, Parent, RegistrationOfficer. Not a UserType and not a security role.</summary>
public sealed class Rule
{
    private Rule() { }

    public Rule(short id, string code, string nameEn, string? nameAr, UserType userType, byte? ageFrom, byte? ageTo, short sortOrder, bool isActive = true)
    {
        Id = id; Code = code; NameEn = nameEn; NameAr = nameAr; UserType = userType; AgeFrom = ageFrom; AgeTo = ageTo; SortOrder = sortOrder; IsActive = isActive;
    }

    public short Id { get; private set; }
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string? NameAr { get; private set; }
    /// <summary>Whom the Rule is for: Internal for RegistrationOfficer, External for the others.</summary>
    public UserType UserType { get; private set; }
    /// <summary>Youngest age (whole years, inclusive) of an age-based Rule. Null for action-assigned Rules (Parent, RegistrationOfficer).</summary>
    public byte? AgeFrom { get; private set; }
    /// <summary>Oldest age (inclusive). Adult uses 120 for "no upper limit".</summary>
    public byte? AgeTo { get; private set; }
    public short SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;
}
