using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Ilmi.Modules.Support.Infrastructure.Persistence;

/// <summary>Values are stored as UTC and come back with Kind = Utc.</summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
    v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

public sealed class NullableUtcDateTimeConverter() : ValueConverter<DateTime?, DateTime?>(
    v => v.HasValue && v.Value.Kind == DateTimeKind.Local ? v.Value.ToUniversalTime() : v,
    v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

internal static class SqlChecks
{
    /// <summary>Arabic or English letters and spaces only (G13). Compared by code point so the ranges are exact.</summary>
    public static string LettersOnly(string column) =>
        $"[{column}] COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^A-Za-zء-ي ]%'";
}
