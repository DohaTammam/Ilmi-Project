using Ilmi.Modules.Support.Domain.Entities;

namespace Ilmi.Modules.Support.Application.Dtos;

/// <summary>An option of the "type of inquiry" dropdown (SRS DDL01).</summary>
public sealed record TicketTypeDto(short Id, string Code, string NameEn, string NameAr);

/// <summary>A ticket state (support.ticket_statuses). The code is the key and the value stored on a ticket.</summary>
public sealed record TicketStatusDto(string Code, string NameEn, string NameAr);

/// <summary>What the user sees after submitting: the five-digit ticket number.</summary>
public sealed record TicketSubmittedDto(Guid TicketId, int TicketNumber, DateTime SubmittedAt);

public static class Mapping
{
    public static TicketTypeDto ToDto(this TicketType t) => new(t.Id, t.Code, t.NameEn, t.NameAr);
    public static TicketStatusDto ToDto(this TicketStatus s) => new(s.Code, s.NameEn, s.NameAr);
}
