using System.Text.RegularExpressions;
using Ilmi.Modules.UsersIdentity.Domain.Entities;
using Ilmi.Modules.UsersIdentity.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Ilmi.Modules.UsersIdentity.Infrastructure.Persistence;

/// <summary>
/// The single DbContext of the Users and Identity module. It is an ASP.NET Core Identity context: <c>users.users</c> is Identity's user
/// table, next to Identity's <c>roles</c>, <c>user_roles</c>, <c>role_claims</c>, <c>user_claims</c>, <c>user_logins</c> and <c>user_tokens</c>
/// (all renamed to snake_case, Guid keys, RESTRICT deletes). The Identity user (<see cref="ApplicationUser"/>) and the Domain
/// <see cref="User"/> share the <c>users.users</c> row. Every table lives in the <c>users</c> schema, including the migrations history table.
/// </summary>
public sealed partial class UsersIdentityDbContext(DbContextOptions<UsersIdentityDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid, IdentityUserClaim<Guid>, IdentityUserRole<Guid>, ApplicationUserLogin,
        IdentityRoleClaim<Guid>, IdentityUserToken<Guid>>(options)
{
    public const string Schema = "users";

    /// <summary>The Domain users (the business side of the users.users row). Identity's own users are the inherited <c>Users</c> set.</summary>
    public DbSet<User> Accounts => Set<User>();
    public DbSet<ExternalUser> ExternalUsers => Set<ExternalUser>();
    public DbSet<InternalUser> InternalUsers => Set<InternalUser>();
    public DbSet<Avatar> Avatars => Set<Avatar>();
    public DbSet<DisabilityType> DisabilityTypes => Set<DisabilityType>();
    public DbSet<UserAccessibilityNeed> UserAccessibilityNeeds => Set<UserAccessibilityNeed>();
    public DbSet<Rule> Rules => Set<Rule>();
    public DbSet<UserRuleAssignment> UserRuleAssignments => Set<UserRuleAssignment>();
    public DbSet<UserRuleHistory> UserRuleHistory => Set<UserRuleHistory>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();

    // authentication: passwords, lockout and external logins are Identity's (users, user_logins); the rest is module-owned
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();
    public DbSet<VerificationLockout> VerificationLockouts => Set<VerificationLockout>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<QuickLoginRegistration> QuickLoginRegistrations => Set<QuickLoginRegistration>();
    public DbSet<LoginAudit> LoginAudits => Set<LoginAudit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        base.OnModelCreating(modelBuilder);          // Identity's tables and relationships
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(UsersIdentityDbContext).Assembly);

        // Identity's tables get the project's snake_case names; their foreign keys are RESTRICT (nothing is hard-deleted).
        modelBuilder.Entity<ApplicationRole>().ToTable("roles");
        modelBuilder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        modelBuilder.Entity<ApplicationUserLogin>().ToTable("user_logins");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        foreach (var identityType in new[] { typeof(IdentityUserRole<Guid>), typeof(IdentityRoleClaim<Guid>), typeof(IdentityUserClaim<Guid>), typeof(ApplicationUserLogin), typeof(IdentityUserToken<Guid>) })
            foreach (var fk in modelBuilder.Model.FindEntityType(identityType)!.GetForeignKeys())
                fk.DeleteBehavior = DeleteBehavior.Restrict;

        // The approved design fixes these Identity key columns at nvarchar(128) (Identity itself defaults to 450).
        modelBuilder.Entity<ApplicationUserLogin>().Property(l => l.LoginProvider).HasMaxLength(128);
        modelBuilder.Entity<ApplicationUserLogin>().Property(l => l.ProviderKey).HasMaxLength(128);
        modelBuilder.Entity<IdentityUserToken<Guid>>().Property(t => t.LoginProvider).HasMaxLength(128);
        modelBuilder.Entity<IdentityUserToken<Guid>>().Property(t => t.Name).HasMaxLength(128);

        // Project convention: snake_case columns everywhere; audit columns have fixed names; created_at/updated_at default to the UTC clock.
        foreach (var entity in modelBuilder.Model.GetEntityTypes().Where(e => e.GetTableName() is not null))
            foreach (var property in entity.GetProperties())
            {
                if (property.FindAnnotation(RelationalAnnotationNames.ColumnName) is null)
                    property.SetColumnName(ColumnName(property.Name));
                var column = property.GetColumnName();
                if (column is "created_at" or "updated_at" && property.ClrType == typeof(DateTime) && property.GetDefaultValueSql() is null && !property.IsPrimaryKey())
                    property.SetDefaultValueSql("SYSUTCDATETIME()");
            }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // All timestamps are UTC datetime2(3).
        configurationBuilder.Properties<DateTime>().HaveColumnType("datetime2(3)").HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveColumnType("datetime2(3)").HaveConversion<NullableUtcDateTimeConverter>();
        configurationBuilder.Properties<DateOnly>().HaveColumnType("date");
        configurationBuilder.Properties<DateOnly?>().HaveColumnType("date");
    }

    /// <summary>Audit properties have fixed column names (the C# names differ); everything else is plain snake_case.</summary>
    private static string ColumnName(string name) => name switch
    {
        "UpdatedOn" => "updated_at",
        "CreatedBy" => "created_by_user_id",
        "UpdatedBy" => "updated_by_user_id",
        "AssignedBy" => "assigned_by_user_id",
        "ChangedBy" => "changed_by_user_id",
        _ => WordBoundary().Replace(name, "$1_$2").ToLowerInvariant()
    };

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex WordBoundary();
}
