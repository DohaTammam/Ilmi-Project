namespace Ilmi.Modules.Platform.Contracts.Dtos;

/// <summary>A row of platform.system_settings as other modules see it.</summary>
/// <param name="Value">Always text; parse it according to <paramref name="ValueType"/>.</param>
/// <param name="ValueType">Int | Duration | Bool | String. A Duration is a whole number in the unit the key name says (seconds, minutes, hours).</param>
public sealed record SystemSettingDto(string Key, string Value, string ValueType);
