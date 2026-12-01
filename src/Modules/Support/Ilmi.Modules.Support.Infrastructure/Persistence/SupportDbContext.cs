using System.Text.RegularExpressions;
using Ilmi.Modules.Support.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Ilmi.Modules.Support.Infrastructure.Persistence;

/// <summary>
/// The DbContext of the Support module (schema <c>support</c>): Contact Us tickets and their attachments.
/// <c>user_id</c> and <c>mobile_country_id</c> of a ticket are logical references to other modules (no foreign keys).
/// </summary>
public sealed partial class SupportDbContext(DbContextOptions<SupportDbContext> options) : DbContext(options)
{
    public const string Schema = "support";
    public const string TicketNumberSequence = "ticket_number_seq";

    public DbSet<TicketType> TicketTypes => Set<TicketType>();
    public DbSet<TicketStatus> TicketStatuses => Set<TicketStatus>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<TicketAttachment> TicketAttachments => Set<TicketAttachment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        // Five-digit ticket numbers. The sequence stops (fails safely) when it runs out instead of reusing numbers.
        modelBuilder.HasSequence<int>(TicketNumberSequence, Schema).StartsAt(10000).IncrementsBy(1).HasMin(10000).HasMax(99999).IsCyclic(false);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SupportDbContext).Assembly);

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
    }

    private static string ToSnakeCase(string name) => WordBoundary().Replace(name, "$1_$2").ToLowerInvariant();

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex WordBoundary();
}
