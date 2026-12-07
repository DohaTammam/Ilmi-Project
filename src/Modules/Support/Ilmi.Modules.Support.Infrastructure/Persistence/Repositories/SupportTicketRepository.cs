using Ilmi.Modules.Support.Application.Abstractions;
using Ilmi.Modules.Support.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ilmi.Modules.Support.Infrastructure.Persistence;

public sealed class SupportTicketRepository(SupportDbContext db) : ISupportTicketRepository
{
    public void Add(SupportTicket ticket) => db.SupportTickets.Add(ticket);

    public Task<TicketType?> GetTicketTypeAsync(short id, CancellationToken ct) =>
        db.TicketTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<TicketType>> GetTicketTypesAsync(CancellationToken ct) =>
        await db.TicketTypes.AsNoTracking().ToListAsync(ct);

    public async Task<IReadOnlyList<TicketStatus>> GetTicketStatusesAsync(CancellationToken ct) =>
        await db.TicketStatuses.AsNoTracking().ToListAsync(ct);
}
