using Ilmi.Modules.Family.Domain.Entities;

namespace Ilmi.Modules.Family.Application.Abstractions;

/// <summary>family.family_links.</summary>
public interface IFamilyLinkRepository
{
    void Add(FamilyLink link);
    /// <summary>The guardian's active links, oldest first.</summary>
    Task<IReadOnlyList<FamilyLink>> GetActiveByGuardianAsync(Guid guardianUserId, CancellationToken ct);
}

/// <summary>The only way the Family use cases commit.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}

/// <summary>The signed-in user of the request (from the Users &amp; Identity session).</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
}
