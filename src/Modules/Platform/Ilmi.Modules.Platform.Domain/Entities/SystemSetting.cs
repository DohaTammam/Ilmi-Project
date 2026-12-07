using System.Globalization;
using Ilmi.Modules.Platform.Domain.Enums;
using Ilmi.SharedKernel.Domain;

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

    public const int MaxValueLength = 500;

    /// <summary>
    /// Changes the value after checking it against <see cref="ValueType"/>: Int = whole number &gt;= 0; Duration = whole number &gt;= 1
    /// (in the unit the key name says); Bool = true/false (stored lower case); String = 1 to 500 characters. updated_at is set by the
    /// persistence interceptor.
    /// </summary>
    public Result ChangeValue(string? value, Guid? updatedBy)
    {
        var text = (value ?? "").Trim();
        string? normalized = ValueType switch
        {
            SettingValueType.Int => long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var i) && i <= int.MaxValue ? i.ToString(CultureInfo.InvariantCulture) : null,
            SettingValueType.Duration => long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var d) && d is >= 1 and <= int.MaxValue ? d.ToString(CultureInfo.InvariantCulture) : null,
            SettingValueType.Bool => bool.TryParse(text, out var b) ? (b ? "true" : "false") : null,
            _ => text.Length is >= 1 and <= MaxValueLength ? text : null
        };
        if (normalized is null) return PlatformErrors.SettingValueInvalid(ValueType);
        SettingValue = normalized;
        UpdatedBy = updatedBy;
        return Result.Success();
    }
}
