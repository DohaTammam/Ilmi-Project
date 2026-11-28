using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Domain.ValueObjects;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.UsersIdentity.Domain.Entities;

/// <summary>
/// users.external_user_profiles: details only External users have. One row per External user; <c>UserId</c> is both primary key and
/// foreign key to users.users. That the account is External is checked by the application when the profile is created (no database
/// composite key). "Has special needs" is not a column: it is true when the profile has at least one accessibility need.
/// </summary>
public sealed class ExternalUser : IAuditable
{
    private readonly List<UserAccessibilityNeed> _accessibilityNeeds = [];

    private ExternalUser() { }

    public Guid UserId { get; private set; }
    public DateOnly DateOfBirth { get; private set; }
    public Gender? Gender { get; private set; }
    /// <summary>Current age group. Set at registration, recalculated by the daily age job using the ranges in users.rules.</summary>
    public LifeStage LifeStage { get; private set; }
    /// <summary>Logical reference to platform.country_calling_codes (no foreign key across modules).</summary>
    public short MobileCountryId { get; private set; }
    public string MobileNationalNumber { get; private set; } = "";
    /// <summary>Full international number, for example +966501234567. Unique across ALL accounts, children included.</summary>
    public string MobileE164 { get; private set; } = "";
    public string QrCode { get; private set; } = "";
    public short? AvatarId { get; private set; }
    public string TermsVersion { get; private set; } = "";
    public DateTime TermsAcceptedAt { get; private set; }
    /// <summary>The user, or the Parent who created the dependent.</summary>
    public Guid TermsAcceptedByUserId { get; private set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedOn { get; set; }
    /// <summary>Not columns of this table (it has created_at/updated_at only); the mapping ignores them.</summary>
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<UserAccessibilityNeed> AccessibilityNeeds => _accessibilityNeeds;

    internal static ExternalUser Create(Guid userId, NewExternalUser d, LifeStage stage, string mobileE164, DateTime now) => new()
    {
        UserId = userId, DateOfBirth = d.DateOfBirth, Gender = d.Gender, LifeStage = stage, MobileCountryId = d.MobileCountryId,
        MobileNationalNumber = d.MobileNationalNumber.Trim(), MobileE164 = mobileE164, QrCode = d.QrCode, AvatarId = d.AvatarId,
        TermsVersion = d.TermsVersion, TermsAcceptedAt = d.TermsAcceptedAt, TermsAcceptedByUserId = d.TermsAcceptedBy ?? userId,
        CreatedAt = now, UpdatedOn = now
    };

    internal void UpdatePreferences(Gender? gender, short? avatarId)
    {
        Gender = gender;
        AvatarId = avatarId;
    }

    /// <summary>For the daily age job. Returns true when the age group changed.</summary>
    public bool RecalculateLifeStage(DateOnly today)
    {
        var stage = AgeBands.Classify(DateOfBirth, today);
        if (stage is null || stage == LifeStage) return false;
        LifeStage = stage.Value;
        return true;
    }

    internal void ReplaceNeeds(IReadOnlyCollection<short> disabilityTypeIds, DateTime now)
    {
        _accessibilityNeeds.RemoveAll(n => !disabilityTypeIds.Contains(n.DisabilityTypeId));
        foreach (var id in disabilityTypeIds.Where(id => _accessibilityNeeds.All(n => n.DisabilityTypeId != id)))
            _accessibilityNeeds.Add(new UserAccessibilityNeed(UserId, id, now));
    }
}

/// <summary>
/// users.internal_users: the one-to-one extension of an Internal (staff) account. Common account attributes (name, email, password,
/// status, Identity fields) stay in users.users. That the account is Internal is checked by the application. Only the columns the approved
/// design defines exist: mobile phone (E.164), avatar, date of birth and the update audit.
/// </summary>
public sealed class InternalUser : IAuditable
{
    private InternalUser() { }

    public Guid UserId { get; private set; }
    /// <summary>International E.164 format, for example +201012345678. Optional.</summary>
    public string? MobilePhone { get; private set; }
    public short? AvatarId { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public DateTime UpdatedOn { get; set; }
    /// <summary>Null means the system made the change (column updated_by_user_id).</summary>
    public Guid? UpdatedBy { get; set; }
    /// <summary>Not columns of this table (it has no created_* columns); the mapping ignores them.</summary>
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    internal static InternalUser Create(Guid userId, string? mobilePhone, short? avatarId, DateOnly? dateOfBirth, DateTime now) =>
        new() { UserId = userId, MobilePhone = mobilePhone, AvatarId = avatarId, DateOfBirth = dateOfBirth, UpdatedOn = now, CreatedAt = now };
}
