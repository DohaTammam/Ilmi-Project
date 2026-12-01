using System.Text.RegularExpressions;
using Ilmi.Modules.Cms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Ilmi.Modules.Cms.Infrastructure.Persistence;

/// <summary>
/// The DbContext of the Cms module (schema <c>cms</c>): a local read cache of the external CMS plus the onboarding log.
/// Nothing here has a foreign key to another module; <c>onboarding_completions.user_id</c> is a logical reference.
/// </summary>
public sealed partial class CmsDbContext(DbContextOptions<CmsDbContext> options) : DbContext(options)
{
    public const string Schema = "cms";

    public DbSet<ContentPage> ContentPages => Set<ContentPage>();
    public DbSet<ExhibitionNode> ExhibitionNodes => Set<ExhibitionNode>();
    public DbSet<ExhibitionNodeTranslation> ExhibitionNodeTranslations => Set<ExhibitionNodeTranslation>();
    public DbSet<Exhibition> Exhibitions => Set<Exhibition>();
    public DbSet<ExhibitionTranslation> ExhibitionTranslations => Set<ExhibitionTranslation>();
    public DbSet<UpdateCategory> UpdateCategories => Set<UpdateCategory>();
    public DbSet<Update> Updates => Set<Update>();
    public DbSet<UpdateTranslation> UpdateTranslations => Set<UpdateTranslation>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<EventTranslation> EventTranslations => Set<EventTranslation>();
    public DbSet<OnboardingCompletion> OnboardingCompletions => Set<OnboardingCompletion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CmsDbContext).Assembly);

        // Project convention: snake_case columns.
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties())
                if (property.FindAnnotation(RelationalAnnotationNames.ColumnName) is null)
                    property.SetColumnName(ToSnakeCase(property.Name));
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // All timestamps are UTC datetime2(3).
        configurationBuilder.Properties<DateTime>().HaveColumnType("datetime2(3)").HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveColumnType("datetime2(3)").HaveConversion<NullableUtcDateTimeConverter>();
        configurationBuilder.Properties<DateOnly>().HaveColumnType("date");
        configurationBuilder.Properties<DateOnly?>().HaveColumnType("date");
    }

    private static string ToSnakeCase(string name) => WordBoundary().Replace(name, "$1_$2").ToLowerInvariant();

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex WordBoundary();
}
