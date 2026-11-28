using Ilmi.Modules.Family.Domain.Enums;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Family.Domain.Entities;

/// <summary>family.family_links: links a guardian (Parent) to a dependent, with history. Unlinking keeps the row with status Unlinked.</summary>
public sealed class FamilyLink : IAuditable
{
    private FamilyLink() { }

    public static FamilyLink Create(Guid guardianUserId, Guid dependentUserId, LinkMethod method, DateTime now, Guid? createdBy = null) => new()
    {
        Id = SequentialGuid.Create(), GuardianUserId = guardianUserId, DependentUserId = dependentUserId, Status = LinkStatus.Active,
        LinkMethod = method, LinkedAt = now, CreatedAt = now, UpdatedOn = now, CreatedBy = createdBy, UpdatedBy = createdBy
    };

    public Guid Id { get; private set; }
    /// <summary>Logical references to users.users.id (no foreign keys across modules).</summary>
    public Guid GuardianUserId { get; private set; }
    public Guid DependentUserId { get; private set; }
    public LinkStatus Status { get; private set; }
    public LinkMethod LinkMethod { get; private set; }
    public DateTime LinkedAt { get; private set; }
    public DateTime? UnlinkedAt { get; private set; }
    public Guid? UnlinkedByUserId { get; private set; }
    public UnlinkReason? UnlinkReason { get; private set; }

    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime UpdatedOn { get; set; }
    public Guid? UpdatedBy { get; set; }
    public byte[] RowVersion { get; private set; } = [];

    public Result Unlink(UnlinkReason reason, Guid unlinkedBy, DateTime now)
    {
        if (Status == LinkStatus.Unlinked) return Error.Failure("Family.AlreadyUnlinked", "The link is already unlinked.");
        Status = LinkStatus.Unlinked; UnlinkedAt = now; UnlinkedByUserId = unlinkedBy; UnlinkReason = reason;
        return Result.Success();
    }
}
