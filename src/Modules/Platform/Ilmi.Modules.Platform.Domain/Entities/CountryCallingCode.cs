namespace Ilmi.Modules.Platform.Domain.Entities;

/// <summary>platform.country_calling_codes: SRS list DDL03. The id is fixed by the seed and must never change.</summary>
public sealed class CountryCallingCode
{
    private CountryCallingCode() { }

    public CountryCallingCode(short id, string nameEn, string nameAr, string callingCode, byte minLength, byte maxLength,
        string? example, bool isDefault, short sortOrder, bool isActive = true)
    {
        Id = id; NameEn = nameEn; NameAr = nameAr; CallingCode = callingCode; MinLength = minLength; MaxLength = maxLength;
        Example = example; IsDefault = isDefault; SortOrder = sortOrder; IsActive = isActive;
    }

    public short Id { get; private set; }
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    /// <summary>For example +966. Not unique (the USA and Canada share +1).</summary>
    public string CallingCode { get; private set; } = "";
    public byte MinLength { get; private set; }
    public byte MaxLength { get; private set; }
    public string? Example { get; private set; }
    /// <summary>Only one row may be the default (filtered unique index).</summary>
    public bool IsDefault { get; private set; }
    public short SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;
}
