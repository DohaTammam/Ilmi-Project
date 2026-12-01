using Ilmi.Modules.Family.Domain.Entities;
using Ilmi.Modules.Family.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ilmi.Modules.Family.Infrastructure.Persistence.Configurations;

/// <summary>family.family_links. Every *_user_id column is a logical reference to users.users.id: no foreign keys across modules.</summary>
public sealed class FamilyLinkConfiguration : IEntityTypeConfiguration<FamilyLink>
{
    public void Configure(EntityTypeBuilder<FamilyLink> b)
    {
        b.ToTable("family_links", t =>
        {
            t.HasCheckConstraint("ck_family_links_status", SqlChecks.In<LinkStatus>("status"));
            t.HasCheckConstraint("ck_family_links_link_method", SqlChecks.In<LinkMethod>("link_method"));
            t.HasCheckConstraint("ck_family_links_unlink_reason", SqlChecks.In<UnlinkReason>("unlink_reason", nullable: true));
            t.HasCheckConstraint("ck_family_links_not_self", "[guardian_user_id] <> [dependent_user_id]");
            // (status = 'Active') = (unlinked_at IS NULL)
            t.HasCheckConstraint("ck_family_links_unlinked_at",
                "([status] = 'Active' AND [unlinked_at] IS NULL) OR ([status] = 'Unlinked' AND [unlinked_at] IS NOT NULL)");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.GuardianUserId).HasColumnName("guardian_user_id");
        b.Property(x => x.DependentUserId).HasColumnName("dependent_user_id");
        b.Property(x => x.UnlinkedByUserId).HasColumnName("unlinked_by_user_id");
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(8).IsUnicode(false).IsRequired();
        b.Property(x => x.LinkMethod).HasConversion<string>().HasMaxLength(10).IsUnicode(false).IsRequired();
        b.Property(x => x.UnlinkReason).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.CreatedBy).HasColumnName("created_by_user_id");
        b.Property(x => x.UpdatedOn).HasColumnName("updated_at").HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedBy).HasColumnName("updated_by_user_id");
        b.Property(x => x.RowVersion).IsRowVersion();
        // The same pair cannot be linked twice at once (ERR014), but can be linked again after unlinking.
        b.HasIndex(x => new { x.GuardianUserId, x.DependentUserId }).IsUnique().HasFilter("[status] = 'Active'")
            .HasDatabaseName("ux_family_links_active_pair");
        b.HasIndex(x => new { x.GuardianUserId, x.Status }).HasDatabaseName("ix_family_links_guardian_status");
        b.HasIndex(x => new { x.DependentUserId, x.Status }).HasDatabaseName("ix_family_links_dependent_status");
    }
}
