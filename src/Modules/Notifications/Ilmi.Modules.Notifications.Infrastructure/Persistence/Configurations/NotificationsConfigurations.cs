using Ilmi.Modules.Notifications.Domain.Entities;
using Ilmi.Modules.Notifications.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ilmi.Modules.Notifications.Infrastructure.Persistence.Configurations;

/// <summary>notifications.notification_templates. Not seeded: the SRS messages MSG001-MSG005 and their categories are not in the repository.</summary>
public sealed class NotificationTemplateConfiguration : IEntityTypeConfiguration<NotificationTemplate>
{
    public void Configure(EntityTypeBuilder<NotificationTemplate> b)
    {
        b.ToTable("notification_templates", t => t.HasCheckConstraint("ck_notification_templates_category", SqlChecks.In<TemplateCategory>("category")));
        b.HasKey(x => x.Code);
        b.Property(x => x.Code).HasMaxLength(20).IsUnicode(false).ValueGeneratedNever();
        b.Property(x => x.Category).HasConversion<string>().HasMaxLength(12).IsUnicode(false).IsRequired();
        b.Property(x => x.Description).HasMaxLength(250);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedOn).HasColumnName("updated_at").HasDefaultValueSql("SYSUTCDATETIME()");
    }
}

/// <summary>notifications.notifications. user_id is a logical reference to users.users.id: no foreign key.</summary>
public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable("notifications", t => t.HasCheckConstraint("ck_notifications_parameters_json", "[parameters_json] IS NULL OR ISJSON([parameters_json]) = 1"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.TemplateCode).HasMaxLength(20).IsUnicode(false).IsRequired();
        b.Property(x => x.ParametersJson).HasColumnType("nvarchar(max)");
        b.Property(x => x.IsRead).HasDefaultValueSql("0");
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasOne<NotificationTemplate>().WithMany().HasForeignKey(x => x.TemplateCode).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true).HasFilter("[deleted_at] IS NULL")
            .HasDatabaseName("ix_notifications_user_created");
        b.HasIndex(x => x.UserId).HasFilter("[is_read] = 0 AND [deleted_at] IS NULL").HasDatabaseName("ix_notifications_user_unread");
        b.HasIndex(x => x.TemplateCode).HasDatabaseName("ix_notifications_template_code");
    }
}

/// <summary>notifications.notification_deliveries: the outbox. user_id is a logical reference to users.users.id.</summary>
public sealed class NotificationDeliveryConfiguration : IEntityTypeConfiguration<NotificationDelivery>
{
    public void Configure(EntityTypeBuilder<NotificationDelivery> b)
    {
        b.ToTable("notification_deliveries", t =>
        {
            t.HasCheckConstraint("ck_notification_deliveries_channel", SqlChecks.In<DeliveryChannel>("channel"));
            t.HasCheckConstraint("ck_notification_deliveries_status", SqlChecks.In<DeliveryStatus>("status"));
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.TemplateCode).HasMaxLength(20).IsUnicode(false).IsRequired();
        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(5).IsUnicode(false).IsRequired();
        b.Property(x => x.RecipientMasked).HasMaxLength(254).IsRequired();
        b.Property(x => x.PayloadEncrypted).HasColumnType("varbinary(max)");
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(8).IsUnicode(false).IsRequired();
        b.Property(x => x.AttemptCount).HasDefaultValueSql("0");
        b.Property(x => x.LastError).HasMaxLength(500);
        b.Property(x => x.ProviderMessageId).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasOne<Notification>().WithMany().HasForeignKey(x => x.NotificationId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne<NotificationTemplate>().WithMany().HasForeignKey(x => x.TemplateCode).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.Status, x.NextAttemptAt }).HasDatabaseName("ix_notification_deliveries_status_next_attempt");
        b.HasIndex(x => x.NotificationId).HasDatabaseName("ix_notification_deliveries_notification_id");
        b.HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true).HasDatabaseName("ix_notification_deliveries_user_created");
        b.HasIndex(x => x.TemplateCode).HasDatabaseName("ix_notification_deliveries_template_code");
    }
}

/// <summary>notifications.push_device_tokens (conditional on a push provider, Q13). user_id is a logical reference: no foreign key.</summary>
public sealed class PushDeviceTokenConfiguration : IEntityTypeConfiguration<PushDeviceToken>
{
    public void Configure(EntityTypeBuilder<PushDeviceToken> b)
    {
        b.ToTable("push_device_tokens", t => t.HasCheckConstraint("ck_push_device_tokens_platform", SqlChecks.In<DevicePlatform>("platform")));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.DeviceId).HasMaxLength(100).IsUnicode(false).IsRequired();
        b.Property(x => x.Platform).HasConversion<string>().HasMaxLength(7).IsUnicode(false).IsRequired();
        b.Property(x => x.Token).HasMaxLength(500).IsRequired();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasIndex(x => new { x.UserId, x.DeviceId }).IsUnique().HasDatabaseName("ux_push_device_tokens_user_device");
        b.HasIndex(x => x.Token).HasDatabaseName("ix_push_device_tokens_token");
    }
}
