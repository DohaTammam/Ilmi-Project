using Ilmi.Modules.Support.Application.Abstractions;
using Ilmi.Modules.Support.Application.Dtos;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Support.Application.Queries.Tickets;

/// <summary>The "type of inquiry" dropdown of the Contact Us form (SRS DDL01). Public.</summary>
public sealed record GetTicketTypesQuery : IQuery<IReadOnlyList<TicketTypeDto>>;

public sealed class GetTicketTypesHandler(ISupportTicketRepository tickets) : IQueryHandler<GetTicketTypesQuery, IReadOnlyList<TicketTypeDto>>
{
    public async Task<Result<IReadOnlyList<TicketTypeDto>>> HandleAsync(GetTicketTypesQuery q, CancellationToken ct) =>
        Result.Success<IReadOnlyList<TicketTypeDto>>((await tickets.GetTicketTypesAsync(ct))
            .Where(t => t.IsActive).OrderBy(t => t.SortOrder).Select(t => t.ToDto()).ToList());
}

/// <summary>The ticket states with their display names (support.ticket_statuses). Only <c>Submitted</c> exists in Phase 1. Public.</summary>
public sealed record GetTicketStatusesQuery : IQuery<IReadOnlyList<TicketStatusDto>>;

public sealed class GetTicketStatusesHandler(ISupportTicketRepository tickets) : IQueryHandler<GetTicketStatusesQuery, IReadOnlyList<TicketStatusDto>>
{
    public async Task<Result<IReadOnlyList<TicketStatusDto>>> HandleAsync(GetTicketStatusesQuery q, CancellationToken ct) =>
        Result.Success<IReadOnlyList<TicketStatusDto>>((await tickets.GetTicketStatusesAsync(ct))
            .Where(s => s.IsActive).OrderBy(s => s.SortOrder).Select(s => s.ToDto()).ToList());
}
