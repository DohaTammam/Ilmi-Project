using Ilmi.Modules.Platform.Domain.Entities;

namespace Ilmi.Modules.Platform.Application.Dtos;

/// <summary>A country for the mobile-number dropdown. MinLength/MaxLength bound the national number (without the calling code).</summary>
public sealed record CountryDto(short Id, string NameEn, string NameAr, string CallingCode, byte MinLength, byte MaxLength, string? Example, bool IsDefault);

public static class Mapping
{
    public static CountryDto ToDto(this CountryCallingCode c) =>
        new(c.Id, c.NameEn, c.NameAr, c.CallingCode, c.MinLength, c.MaxLength, c.Example, c.IsDefault);
}
