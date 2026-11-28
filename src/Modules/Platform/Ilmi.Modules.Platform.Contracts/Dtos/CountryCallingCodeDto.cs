namespace Ilmi.Modules.Platform.Contracts.Dtos;

/// <summary>A country of the SRS list DDL03 as other modules see it. MinLength/MaxLength bound the national mobile number (without the calling code).</summary>
public sealed record CountryCallingCodeDto(short Id, string CallingCode, byte MinLength, byte MaxLength, bool IsActive);
