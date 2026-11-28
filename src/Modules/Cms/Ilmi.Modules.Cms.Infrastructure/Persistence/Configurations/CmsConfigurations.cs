using Ilmi.Modules.Cms.Domain.Entities;
using Ilmi.Modules.Cms.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ilmi.Modules.Cms.Infrastructure.Persistence.Configurations;

internal static class CacheColumns
{
    /// <summary>source_hash (varchar(64)), is_published, source_updated_at, fetched_at (spec 5.0).</summary>
    public static void Configure<T>(EntityTypeBuilder<T> b) where T : CacheEntity
    {
        b.Property(x => x.SourceHash).HasMaxLength(64).IsUnicode(false).IsRequired();
    }

    /// <summary>source_id varchar(100) NOT NULL (proposed type: the spec leaves it open).</summary>
    public static void SourceId<T>(EntityTypeBuilder<T> b, System.Linq.Expressions.Expression<Func<T, string>> property) where T : class
    {
        b.Property(property).HasMaxLength(100).IsUnicode(false).IsRequired();
    }

    public static void Locale<T>(EntityTypeBuilder<T> b, System.Linq.Expressions.Expression<Func<T, Locale>> property) where T : class
    {
        b.Property(property).HasColumnType("char(2)").HasConversion<LocaleConverter>().IsRequired();
    }
}

public sealed class ContentPageConfiguration : IEntityTypeConfiguration<ContentPage>
{
    public void Configure(EntityTypeBuilder<ContentPage> b)
    {
        b.ToTable("content_pages", t =>
        {
            t.HasCheckConstraint("ck_content_pages_locale", SqlChecks.LocaleCheck);
            t.HasCheckConstraint("ck_content_pages_payload_json", "ISJSON([payload]) = 1");
        });
        b.HasKey(x => new { x.PageKey, x.Locale });
        b.Property(x => x.PageKey).HasMaxLength(50).IsUnicode(false);
        CacheColumns.Locale(b, x => x.Locale);
        b.Property(x => x.Payload).HasColumnType("nvarchar(max)").IsRequired();
        CacheColumns.Configure(b);
    }
}

public sealed class ExhibitionNodeConfiguration : IEntityTypeConfiguration<ExhibitionNode>
{
    public void Configure(EntityTypeBuilder<ExhibitionNode> b)
    {
        b.ToTable("exhibition_nodes", t => t.HasCheckConstraint("ck_exhibition_nodes_node_type", SqlChecks.In<NodeType>("node_type")));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.NodeType).HasConversion<string>().HasMaxLength(8).IsUnicode(false).IsRequired();
        CacheColumns.SourceId(b, x => x.SourceId);
        CacheColumns.Configure(b);
        b.HasOne<ExhibitionNode>().WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.ParentId).HasDatabaseName("ix_exhibition_nodes_parent_id");
        b.HasIndex(x => x.SourceId).IsUnique().HasDatabaseName("ux_exhibition_nodes_source_id");
    }
}

public sealed class ExhibitionNodeTranslationConfiguration : IEntityTypeConfiguration<ExhibitionNodeTranslation>
{
    public void Configure(EntityTypeBuilder<ExhibitionNodeTranslation> b)
    {
        b.ToTable("exhibition_node_translations", t => t.HasCheckConstraint("ck_exhibition_node_translations_locale", SqlChecks.LocaleCheck));
        b.HasKey(x => new { x.NodeId, x.Locale });
        CacheColumns.Locale(b, x => x.Locale);
        b.Property(x => x.Name).HasMaxLength(250).IsRequired();
        b.HasOne<ExhibitionNode>().WithMany().HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ExhibitionConfiguration : IEntityTypeConfiguration<Exhibition>
{
    public void Configure(EntityTypeBuilder<Exhibition> b)
    {
        b.ToTable("exhibitions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Category).HasMaxLength(7).IsUnicode(false);          // provisional
        b.Property(x => x.ImageUrl).HasMaxLength(500);                           // proposed type
        b.Property(x => x.VideoUrl).HasMaxLength(500);
        CacheColumns.SourceId(b, x => x.SourceId);
        CacheColumns.Configure(b);
        b.HasOne<ExhibitionNode>().WithMany().HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.IsPublished, x.NodeId }).HasDatabaseName("ix_exhibitions_published_node");
        b.HasIndex(x => x.TrendingOrder).HasFilter("[is_trending] = 1").HasDatabaseName("ix_exhibitions_trending_order");
        b.HasIndex(x => x.SourceId).IsUnique().HasDatabaseName("ux_exhibitions_source_id");
    }
}

public sealed class ExhibitionTranslationConfiguration : IEntityTypeConfiguration<ExhibitionTranslation>
{
    public void Configure(EntityTypeBuilder<ExhibitionTranslation> b)
    {
        b.ToTable("exhibition_translations", t => t.HasCheckConstraint("ck_exhibition_translations_locale", SqlChecks.LocaleCheck));
        b.HasKey(x => new { x.ExhibitionId, x.Locale });
        CacheColumns.Locale(b, x => x.Locale);
        b.Property(x => x.Name).HasMaxLength(250).IsRequired();
        b.Property(x => x.Description).HasColumnType("nvarchar(max)");
        b.Property(x => x.Location).HasColumnType("nvarchar(max)");
        b.Property(x => x.Price).HasColumnType("nvarchar(max)");
        b.Property(x => x.TargetAudience).HasColumnType("nvarchar(max)");
        b.Property(x => x.Duration).HasColumnType("nvarchar(max)");
        b.Property(x => x.Disclaimer).HasColumnType("nvarchar(max)");
        b.HasOne<Exhibition>().WithMany().HasForeignKey(x => x.ExhibitionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class UpdateCategoryConfiguration : IEntityTypeConfiguration<UpdateCategory>
{
    public void Configure(EntityTypeBuilder<UpdateCategory> b)
    {
        b.ToTable("update_categories");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();          // identity: the spec does not say the id is seeded
        b.Property(x => x.NameEn).HasMaxLength(100).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(100).IsRequired();
        CacheColumns.SourceId(b, x => x.SourceId);
        CacheColumns.Configure(b);
        b.HasIndex(x => x.SourceId).IsUnique().HasDatabaseName("ux_update_categories_source_id");
    }
}

public sealed class UpdateConfiguration : IEntityTypeConfiguration<Update>
{
    public void Configure(EntityTypeBuilder<Update> b)
    {
        b.ToTable("updates", t => t.HasCheckConstraint("ck_updates_update_type", SqlChecks.In<UpdateType>("update_type")));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.UpdateType).HasConversion<string>().HasMaxLength(12).IsUnicode(false).IsRequired();
        b.Property(x => x.ImageUrl).HasMaxLength(500);
        CacheColumns.SourceId(b, x => x.SourceId);
        CacheColumns.Configure(b);
        b.HasOne<UpdateCategory>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.IsPublished, x.PublishedAt }).IsDescending(false, true).HasDatabaseName("ix_updates_published_published_at");
        b.HasIndex(x => x.CategoryId).HasDatabaseName("ix_updates_category_id");
        b.HasIndex(x => x.SourceId).IsUnique().HasDatabaseName("ux_updates_source_id");
    }
}

public sealed class UpdateTranslationConfiguration : IEntityTypeConfiguration<UpdateTranslation>
{
    public void Configure(EntityTypeBuilder<UpdateTranslation> b)
    {
        b.ToTable("update_translations", t => t.HasCheckConstraint("ck_update_translations_locale", SqlChecks.LocaleCheck));
        b.HasKey(x => new { x.UpdateId, x.Locale });
        CacheColumns.Locale(b, x => x.Locale);
        b.Property(x => x.Title).HasMaxLength(250).IsRequired();
        b.Property(x => x.Brief).HasColumnType("nvarchar(max)");
        b.Property(x => x.Body).HasColumnType("nvarchar(max)");
        b.HasOne<Update>().WithMany().HasForeignKey(x => x.UpdateId).OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>TENTATIVE (Q2). Uniqueness is on (source_system, source_id).</summary>
public sealed class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> b)
    {
        b.ToTable("events", t => t.HasCheckConstraint("ck_events_raw_payload_json", "[raw_payload] IS NULL OR ISJSON([raw_payload]) = 1"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.SourceSystem).HasMaxLength(50).IsUnicode(false).IsRequired();
        CacheColumns.SourceId(b, x => x.SourceId);
        b.Property(x => x.ImageUrl).HasMaxLength(500);
        b.Property(x => x.RawPayload).HasColumnType("nvarchar(max)");
        CacheColumns.Configure(b);
        b.HasIndex(x => new { x.SourceSystem, x.SourceId }).IsUnique().HasDatabaseName("ux_events_source_system_source_id");
        b.HasIndex(x => new { x.IsPublished, x.StartsAt }).HasDatabaseName("ix_events_published_starts_at");
    }
}

public sealed class EventTranslationConfiguration : IEntityTypeConfiguration<EventTranslation>
{
    public void Configure(EntityTypeBuilder<EventTranslation> b)
    {
        b.ToTable("event_translations", t => t.HasCheckConstraint("ck_event_translations_locale", SqlChecks.LocaleCheck));
        b.HasKey(x => new { x.EventId, x.Locale });
        CacheColumns.Locale(b, x => x.Locale);
        b.Property(x => x.Title).HasMaxLength(250).IsRequired();
        b.Property(x => x.Description).HasColumnType("nvarchar(max)");
        b.HasOne<Event>().WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Application data (not cache). user_id is a logical reference to users.users: no foreign key.</summary>
public sealed class OnboardingCompletionConfiguration : IEntityTypeConfiguration<OnboardingCompletion>
{
    public void Configure(EntityTypeBuilder<OnboardingCompletion> b)
    {
        b.ToTable("onboarding_completions", t => t.HasCheckConstraint("ck_onboarding_completions_platform", SqlChecks.In<DevicePlatform>("platform", nullable: true)));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedOnAdd();
        b.Property(x => x.DeviceId).HasMaxLength(100).IsUnicode(false).IsRequired();
        b.Property(x => x.Platform).HasConversion<string>().HasMaxLength(7).IsUnicode(false);
        b.HasIndex(x => x.DeviceId).HasDatabaseName("ix_onboarding_completions_device_id");
        b.HasIndex(x => x.UserId).HasDatabaseName("ix_onboarding_completions_user_id");
    }
}
