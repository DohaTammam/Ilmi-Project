using Ilmi.Modules.Platform.Domain.Enums;

namespace Ilmi.Modules.Platform.Domain.Entities;

/// <summary>platform.system_settings: key/value business settings changeable without a release. Created by the seed only.</summary>
public sealed class SystemSetting
{
    private SystemSetting() { }

    public SystemSetting(string settingKey, string settingValue, SettingValueType valueType, string? description, DateTime createdAt)
    {
        SettingKey = settingKey; SettingValue = settingValue; ValueType = valueType; Description = description;
        CreatedAt = createdAt; UpdatedOn = createdAt;
    }

    public string SettingKey { get; private set; } = "";
    /// <summary>Always stored as text; parsed using <see cref="ValueType"/>.</summary>
    public string SettingValue { get; private set; } = "";
    public SettingValueType ValueType { get; private set; }
    public string? Description { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedOn { get; private set; }
    /// <summary>Logical reference to users.users.id (no foreign key across modules). Null when the value came from the seed.</summary>
    public Guid? UpdatedBy { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public void ChangeValue(string value, Guid? updatedBy)
    {
        SettingValue = value;
        UpdatedBy = updatedBy;
    }
}
