using Ilmi.Modules.UsersIdentity.Domain.Entities;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Domain.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ilmi.Modules.UsersIdentity.Infrastructure.Persistence.Configurations;

public sealed class AvatarConfiguration : IEntityTypeConfiguration<Avatar>
{
    public void Configure(EntityTypeBuilder<Avatar> b)
    {
        b.ToTable("avatars");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(40).IsUnicode(false).IsRequired();
        b.Property(x => x.NameEn).HasMaxLength(100).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(100);
        b.Property(x => x.ImageKey).HasMaxLength(250).IsRequired();
        b.HasIndex(x => x.Code).IsUnique().HasDatabaseName("ux_avatars_code");
        // No seed: the avatar names and image keys are not defined (Arabic names are an open question, Q25).
    }
}

/// <summary>Lookup from SRS DDL02. Seeded with HasData, so the migration is idempotent by primary key.</summary>
public sealed class DisabilityTypeConfiguration : IEntityTypeConfiguration<DisabilityType>
{
    public void Configure(EntityTypeBuilder<DisabilityType> b)
    {
        b.ToTable("disability_types");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(40).IsUnicode(false).IsRequired();
        b.Property(x => x.NameEn).HasMaxLength(100).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Code).IsUnique().HasDatabaseName("ux_disability_types_code");

        b.HasData(
            new DisabilityType(1, "UnableToWalk", "Unable to Walk", "عدم القدرة على المشي", 1),
            new DisabilityType(2, "UnableToWalkLongDistances", "Unable to Walk Long Distances", "عدم القدرة على المشي لمسافات طويلة", 2),
            new DisabilityType(3, "VisualImpairmentBlindness", "Visual Impairment / Blindness", "ضعف البصر / العمى", 3),
            new DisabilityType(4, "HearingLossDeafness", "Hearing Loss / Deafness", "فقد حاسة السمع", 4));
    }
}

/// <summary>The five business Rules. Age-based Rules carry their age range; action-assigned Rules (Parent, RegistrationOfficer) have none.</summary>
public sealed class RuleConfiguration : IEntityTypeConfiguration<Rule>
{
    public void Configure(EntityTypeBuilder<Rule> b)
    {
        b.ToTable("rules", t =>
        {
            t.HasCheckConstraint("ck_rules_user_type", SqlChecks.In<UserType>("user_type"));
            t.HasCheckConstraint("CK_rules_age_range",
                "([age_from] IS NOT NULL AND [age_to] IS NOT NULL AND [age_from] <= [age_to]) OR ([age_from] IS NULL AND [age_to] IS NULL)");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(30).IsUnicode(false).IsRequired();
        b.Property(x => x.NameEn).HasMaxLength(100).IsRequired();
        b.Property(x => x.NameAr).HasMaxLength(100);
        b.Property(x => x.UserType).HasConversion<string>().HasMaxLength(8).IsUnicode(false).IsRequired();
        b.HasIndex(x => x.Code).IsUnique().HasDatabaseName("ux_rules_code");

        // Age ranges stay consistent with the life stages: Child 6-12, Teen 13-16, Adult 17+ (120 = no upper limit).
        b.HasData(
            new Rule(RuleIds.Child, RuleCodes.Child, "Child", null, UserType.External, 6, 12, 1),
            new Rule(RuleIds.Teen, RuleCodes.Teen, "Teen", null, UserType.External, 13, 16, 2),
            new Rule(RuleIds.Adult, RuleCodes.Adult, "Adult", null, UserType.External, 17, 120, 3),
            new Rule(RuleIds.Parent, RuleCodes.Parent, "Parent", null, UserType.External, null, null, 4),
            new Rule(RuleIds.RegistrationOfficer, RuleCodes.RegistrationOfficer, "Registration Officer", null, UserType.Internal, null, null, 5));
    }
}
