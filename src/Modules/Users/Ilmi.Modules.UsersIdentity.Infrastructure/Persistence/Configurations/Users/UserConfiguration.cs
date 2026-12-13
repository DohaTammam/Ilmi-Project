using Ilmi.Modules.UsersIdentity.Application.Common;
using Ilmi.Modules.UsersIdentity.Domain.Entities;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Infrastructure.Persistence.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ilmi.Modules.UsersIdentity.Infrastructure.Persistence.Configurations;

/// <summary>
/// The Identity side of <c>users.users</c>. The Domain <see cref="User"/> maps the same table and shares the row
/// (table splitting on the primary key). Email is the login identifier.
/// </summary>
public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> b)
    {
        b.ToTable("users");
        b.Property(x => x.Id).ValueGeneratedNever();     // sequential GUIDs are created by the domain (SequentialGuid)

        // Email and normalized email are the login identifier: NOT NULL and unique. User name is always equal to the email.
        b.Property(x => x.UserName).IsRequired();
        b.Property(x => x.NormalizedUserName).IsRequired();
        b.HasIndex(x => x.NormalizedUserName).IsUnique().HasDatabaseName(ConstraintNames.UniqueUserName).HasFilter(null);
        b.HasIndex(x => x.NormalizedEmail).IsUnique().HasDatabaseName(ConstraintNames.UniqueNormalizedEmail).HasFilter(null);

        // Email and normalized email are the two columns that both entities map: same name, same definition, same value.
        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(256).IsRequired();
        b.Property(x => x.NormalizedEmail).HasColumnName("normalized_email").HasMaxLength(256).IsRequired();

        // Table splitting: one users row = one Identity user + one Domain user. The Domain user is required, so its columns are NOT NULL.
        b.HasOne(x => x.Account).WithOne().HasForeignKey<User>(u => u.Id);
        b.Navigation(x => x.Account).IsRequired();
    }
}

/// <summary>The business side of <c>users.users</c>: the shared account fields of both user types.</summary>
public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    private const string NameCheck = "COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^A-Za-zء-ي ]%'";

    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users", t =>
        {
            t.HasCheckConstraint("ck_users_user_type", SqlChecks.In<UserType>("user_type"));
            t.HasCheckConstraint("ck_users_account_status", SqlChecks.In<AccountStatus>("account_status"));
            t.HasCheckConstraint("ck_users_activation_expiry", "[account_status] <> 'PendingActivation' OR [activation_expires_at] IS NOT NULL");
            t.HasCheckConstraint("ck_users_first_name", $"[first_name] {NameCheck}");   // G13: Arabic/English letters and spaces only
            t.HasCheckConstraint("ck_users_last_name", $"[last_name] {NameCheck}");
        });

        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.UserType).HasConversion<string>().HasMaxLength(8).IsUnicode(false).IsRequired();
        b.Property(x => x.FirstName).HasMaxLength(250).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(250).IsRequired();
        // Email and normalized email are the two columns shared with Identity's user entity (identical definition).
        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(256).IsRequired();
        b.Property(x => x.NormalizedEmail).HasColumnName("normalized_email").HasMaxLength(256).IsRequired();
        b.Property(x => x.AccountStatus).HasConversion<string>().HasMaxLength(17).IsUnicode(false).IsRequired().HasDefaultValueSql("'Active'");
        b.Property(x => x.IsActive).HasDefaultValue(true).HasSentinel(true);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Ignore(x => x.IsExternal);
        b.Ignore(x => x.CanSignIn);
        b.Ignore(x => x.AccessibilityNeeds).Ignore(x => x.RuleAssignments);
        b.Ignore(x => x.DateOfBirth).Ignore(x => x.Gender).Ignore(x => x.LifeStage).Ignore(x => x.QrCode).Ignore(x => x.AvatarId).Ignore(x => x.MobileE164);

        // The expiry job finds pending accounts quickly.
        b.HasIndex(x => x.ActivationExpiresAt).HasFilter("[account_status] = 'PendingActivation'").HasDatabaseName("ix_users_activation_expires_at");

        b.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedBy).OnDelete(DeleteBehavior.Restrict);

        // 1 : 0..1 with each profile. The application checks the user type; the database only ties the rows together.
        b.HasOne(x => x.ExternalUser).WithOne().HasForeignKey<ExternalUser>(e => e.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.InternalUser).WithOne().HasForeignKey<InternalUser>(e => e.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Settings).WithOne().HasForeignKey<UserSettings>(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.CurrentRule).WithOne().HasForeignKey<UserRuleAssignment>(a => a.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.RuleHistory).WithOne().HasForeignKey(h => h.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Navigation(x => x.RuleHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>users.external_user_profiles: profile of External users. Primary key and foreign key <c>user_id</c> to users.users.</summary>
public sealed class ExternalUserConfiguration : IEntityTypeConfiguration<ExternalUser>
{
    public void Configure(EntityTypeBuilder<ExternalUser> b)
    {
        b.ToTable("external_user_profiles", t =>
        {
            t.HasCheckConstraint("ck_external_user_profiles_gender", SqlChecks.In<Gender>("gender", nullable: true));
            t.HasCheckConstraint("ck_external_user_profiles_life_stage", SqlChecks.In<LifeStage>("life_stage"));
            t.HasCheckConstraint("ck_external_user_profiles_mobile_digits", "[mobile_national_number] NOT LIKE '%[^0-9]%'");
            t.HasCheckConstraint("ck_external_user_profiles_qr_code", "LEN([qr_code]) = 10 AND [qr_code] NOT LIKE '%[^0-9A-Z]%'");
        });
        b.HasKey(x => x.UserId);
        b.Property(x => x.UserId).ValueGeneratedNever();
        b.Property(x => x.Gender).HasConversion<string>().HasMaxLength(6).IsUnicode(false);
        b.Property(x => x.LifeStage).HasConversion<string>().HasMaxLength(5).IsUnicode(false).IsRequired();
        // MobileCountryId is a logical reference to platform.country_calling_codes: no foreign key across modules.
        b.Property(x => x.MobileNationalNumber).HasMaxLength(15).IsUnicode(false).IsRequired();
        b.Property(x => x.MobileE164).HasColumnName("mobile_e164").HasMaxLength(16).IsUnicode(false).IsRequired();
        b.Property(x => x.QrCode).HasColumnType("char(10)").UseCollation("Latin1_General_100_BIN2").IsRequired();
        b.Property(x => x.TermsVersion).HasMaxLength(20).IsUnicode(false).IsRequired();
        b.Property(x => x.TermsAcceptedByUserId).HasColumnName("terms_accepted_by_user_id");
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Ignore(x => x.CreatedBy).Ignore(x => x.UpdatedBy);   // the table has created_at/updated_at only

        // Not unique since BR05: dependents may share a mobile number. Self-registration still refuses a mobile in use (application check).
        b.HasIndex(x => x.MobileE164).HasDatabaseName("ix_external_user_profiles_mobile_e164");
        b.HasIndex(x => x.QrCode).IsUnique().HasDatabaseName(ConstraintNames.UniqueQrCode);
        b.HasIndex(x => x.AvatarId).HasDatabaseName("ix_external_user_profiles_avatar_id");
        b.HasIndex(x => x.TermsAcceptedByUserId).HasDatabaseName("ix_external_user_profiles_terms_accepted_by");
        b.HasOne<Avatar>().WithMany().HasForeignKey(x => x.AvatarId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.TermsAcceptedByUserId).OnDelete(DeleteBehavior.Restrict);
        // The needs belong to the profile: CASCADE.
        b.HasMany(x => x.AccessibilityNeeds).WithOne().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.AccessibilityNeeds).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>users.internal_users: the one-to-one extension of Internal (staff) accounts. Only the columns the approved design defines.</summary>
public sealed class InternalUserConfiguration : IEntityTypeConfiguration<InternalUser>
{
    public void Configure(EntityTypeBuilder<InternalUser> b)
    {
        b.ToTable("internal_users");
        b.HasKey(x => x.UserId);
        b.Property(x => x.UserId).ValueGeneratedNever();
        b.Property(x => x.MobilePhone).HasMaxLength(16).IsUnicode(false);
        b.Property(x => x.UpdatedBy).HasColumnName("updated_by_user_id");
        b.Ignore(x => x.CreatedAt).Ignore(x => x.CreatedBy);   // the table has no created_* columns

        b.HasIndex(x => x.AvatarId).HasDatabaseName("ix_internal_users_avatar_id");
        b.HasIndex(x => x.UpdatedBy).HasDatabaseName("ix_internal_users_updated_by_user_id");
        b.HasOne<Avatar>().WithMany().HasForeignKey(x => x.AvatarId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UpdatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    public void Configure(EntityTypeBuilder<UserSettings> b)
    {
        b.ToTable("user_settings", t => t.HasCheckConstraint("ck_user_settings_language", "[language] IN ('ar','en')"));
        b.HasKey(x => x.UserId);
        b.Property(x => x.UserId).ValueGeneratedNever();
        // Language and the two email opt-ins are stored. Accessibility modes belong to the Frontend.
        b.Property(x => x.Language).HasColumnType("char(2)")
            .HasConversion(v => v == Language.Ar ? "ar" : "en", v => v == "ar" ? Language.Ar : Language.En).IsRequired();
        b.Property(x => x.MarketingEmailsOptIn).HasDefaultValue(false);
        b.Property(x => x.NewsletterOptIn).HasDefaultValue(false);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Ignore(x => x.CreatedBy).Ignore(x => x.UpdatedBy);   // the table has created_at/updated_at only
    }
}
