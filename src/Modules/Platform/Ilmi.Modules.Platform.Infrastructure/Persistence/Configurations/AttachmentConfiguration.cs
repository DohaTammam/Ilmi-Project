using Ilmi.Modules.Platform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ilmi.Modules.Platform.Infrastructure.Persistence.Configurations;

/// <summary>platform.attachments (design revision 3). No foreign keys at all: user ids are logical references to Users &amp; Identity.</summary>
public sealed class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> b)
    {
        b.ToTable("attachments", t =>
        {
            t.HasCheckConstraint("ck_attachments_size_bytes", "[size_bytes] > 0");
            t.HasCheckConstraint("ck_attachments_soft_delete",
                "([is_deleted] = 0 AND [deleted_at] IS NULL AND [deleted_by_user_id] IS NULL) OR ([is_deleted] = 1 AND [deleted_at] IS NOT NULL)");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.OriginalFileName).HasMaxLength(Attachment.MaxFileNameLength).IsRequired();
        b.Property(x => x.StoredFileName).HasMaxLength(255).IsRequired();
        b.Property(x => x.FileExtension).HasMaxLength(Attachment.MaxExtensionLength).IsUnicode(false).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(Attachment.MaxContentTypeLength).IsUnicode(false).IsRequired();
        b.Property(x => x.StoragePath).HasMaxLength(500).IsRequired();
        b.Property(x => x.Sha256).HasColumnType("binary(32)");
        b.Property(x => x.UploadedBy).HasColumnName("uploaded_by_user_id");
        b.Property(x => x.UploadedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.Property(x => x.DeletedBy).HasColumnName("deleted_by_user_id");

        b.HasIndex(x => x.StoragePath).IsUnique().HasDatabaseName("ux_attachments_storage_path");
        b.HasIndex(x => new { x.UploadedBy, x.UploadedAt }).IsDescending(false, true).HasDatabaseName("ix_attachments_uploaded_by_uploaded_at");
        b.HasIndex(x => x.Sha256).HasFilter("[sha256] IS NOT NULL").HasDatabaseName("ix_attachments_sha256");
        // Finds soft-deleted files for the storage clean-up job.
        b.HasIndex(x => x.DeletedAt).HasFilter("[is_deleted] = 1").HasDatabaseName("ix_attachments_deleted_at");
    }
}
