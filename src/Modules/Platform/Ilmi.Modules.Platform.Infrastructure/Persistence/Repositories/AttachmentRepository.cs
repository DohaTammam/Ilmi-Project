using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ilmi.Modules.Platform.Infrastructure.Persistence;

public sealed class AttachmentRepository(PlatformDbContext db) : IAttachmentRepository
{
    public void Add(Attachment attachment) => db.Attachments.Add(attachment);

    public Task<Attachment?> GetAsync(Guid id, CancellationToken ct) => db.Attachments.FirstOrDefaultAsync(a => a.Id == id, ct);
}

public sealed class UnitOfWork(PlatformDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
