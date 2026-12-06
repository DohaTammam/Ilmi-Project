using Ilmi.Modules.Support.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ilmi.Modules.Support.Infrastructure.Persistence.Configurations;

public sealed class TicketTypeConfiguration : IEntityTypeConfiguration<TicketType>
{
    public void Configure(EntityTypeBuilder<TicketType> b)
    {
        b.ToTable("ticket_types");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(30).IsUnicode(false).IsRequired();
        b.Property(x => x.NameEn).HasMaxLength(100).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Code).IsUnique().HasDatabaseName("ux_ticket_types_code");
        // The five request types of SRS list DDL01 (docs/db-final/db-seed-data.md 4.1). The codes are the proposed ones from that document.
        b.HasData(
            new TicketType(1, "Feedback", "Feedback", "الملاحظات", 1),
            new TicketType(2, "BugReport", "Bug Report", "إبلاغ عن مشكلة تقنية", 2),
            new TicketType(3, "Inquiry", "Inquiry", "استفسار", 3),
            new TicketType(4, "Complaint", "Complaints", "الشكاوى", 4),
            new TicketType(5, "Other", "Other", "اخرى", 5));
    }
}

public sealed class TicketStatusConfiguration : IEntityTypeConfiguration<TicketStatus>
{
    public void Configure(EntityTypeBuilder<TicketStatus> b)
    {
        b.ToTable("ticket_statuses");
        b.HasKey(x => x.Code);
        b.Property(x => x.Code).HasMaxLength(30).IsUnicode(false);
        b.Property(x => x.NameEn).HasMaxLength(100).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(100).IsRequired();
        // Only Submitted is seeded in Phase 1; the staff workflow adds states later.
        b.HasData(new TicketStatus(TicketStatusCodes.Submitted, "Submitted", "تم الإرسال", 1));
    }
}

public sealed class SupportTicketConfiguration : IEntityTypeConfiguration<SupportTicket>
{
    public void Configure(EntityTypeBuilder<SupportTicket> b)
    {
        b.ToTable("support_tickets", t =>
        {
            t.HasCheckConstraint("ck_support_tickets_ticket_number", "[ticket_number] BETWEEN 10000 AND 99999");
            t.HasCheckConstraint("ck_support_tickets_first_name", SqlChecks.LettersOnly("first_name"));
            t.HasCheckConstraint("ck_support_tickets_last_name", SqlChecks.LettersOnly("last_name"));
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TicketNumber).ValueGeneratedOnAdd()
            .HasDefaultValueSql($"NEXT VALUE FOR [{SupportDbContext.Schema}].[{SupportDbContext.TicketNumberSequence}]");
        b.Property(x => x.StatusCode).HasMaxLength(30).IsUnicode(false).IsRequired().HasDefaultValueSql("'Submitted'");
        b.Property(x => x.FirstName).HasMaxLength(250).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(250).IsRequired();
        b.Property(x => x.Email).HasMaxLength(254).IsRequired();
        b.Property(x => x.MobileNationalNumber).HasMaxLength(15).IsUnicode(false).IsRequired();
        b.Property(x => x.Title).HasMaxLength(100);                    // deferred (Q15): optional for now
        b.Property(x => x.Description).HasMaxLength(2500).IsRequired();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()").ValueGeneratedOnAdd();
        b.Property(x => x.UpdatedOn).HasColumnName("updated_at").HasDefaultValueSql("SYSUTCDATETIME()").ValueGeneratedOnAdd();
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasIndex(x => x.TicketNumber).IsUnique().HasDatabaseName("ux_support_tickets_ticket_number");
        b.HasIndex(x => new { x.UserId, x.SubmittedAt }).IsDescending(false, true).HasDatabaseName("ix_support_tickets_user_submitted");
        b.HasIndex(x => x.Email).HasDatabaseName("ix_support_tickets_email");
        b.HasIndex(x => x.TicketTypeId).HasDatabaseName("ix_support_tickets_ticket_type_id");
        b.HasIndex(x => x.StatusCode).HasDatabaseName("ix_support_tickets_status_code");

        b.HasOne<TicketType>().WithMany().HasForeignKey(x => x.TicketTypeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<TicketStatus>().WithMany().HasForeignKey(x => x.StatusCode).OnDelete(DeleteBehavior.Restrict);
        // UserId and MobileCountryId: logical references to Users & Identity and Platform. No foreign keys.
    }
}

public sealed class TicketAttachmentConfiguration : IEntityTypeConfiguration<TicketAttachment>
{
    public void Configure(EntityTypeBuilder<TicketAttachment> b)
    {
        b.ToTable("ticket_attachments", t =>
        {
            t.HasCheckConstraint("ck_ticket_attachments_attachment_no", "[attachment_no] BETWEEN 1 AND 5");
            t.HasCheckConstraint("ck_ticket_attachments_file_extension", "[file_extension] IN ('jpg','jpeg','png','pdf','pptx','doc','docx')");
            t.HasCheckConstraint("ck_ticket_attachments_size_bytes", "[size_bytes] <= 3145728");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.FileName).HasMaxLength(255).IsRequired();
        b.Property(x => x.FileExtension).HasMaxLength(5).IsUnicode(false).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(150).IsUnicode(false).IsRequired();
        b.Property(x => x.Sha256).HasColumnType("binary(32)").IsRequired();
        b.Property(x => x.StorageKey).HasMaxLength(500).IsRequired();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()").ValueGeneratedOnAdd();

        b.HasIndex(x => new { x.TicketId, x.AttachmentNo }).IsUnique().HasDatabaseName("ux_ticket_attachments_ticket_no");
        b.HasIndex(x => new { x.TicketId, x.Sha256 }).IsUnique().HasDatabaseName("ux_ticket_attachments_ticket_sha256");
        b.HasOne<SupportTicket>().WithMany().HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
    }
}
