using Ilmi.Modules.Support.Domain.Entities;

namespace Ilmi.Modules.Support.Application.Abstractions;

/// <summary>Contact Us tickets and the "type of inquiry" lookup (support schema).</summary>
public interface ISupportTicketRepository
{
    void Add(SupportTicket ticket);
    Task<TicketType?> GetTicketTypeAsync(short id, CancellationToken ct);
    Task<IReadOnlyList<TicketType>> GetTicketTypesAsync(CancellationToken ct);
    Task<IReadOnlyList<TicketStatus>> GetTicketStatusesAsync(CancellationToken ct);
}

/// <summary>The only way the Support use cases commit.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>The signed-in user of the request, if any. Contact Us is open to guests, so null is normal.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
}
