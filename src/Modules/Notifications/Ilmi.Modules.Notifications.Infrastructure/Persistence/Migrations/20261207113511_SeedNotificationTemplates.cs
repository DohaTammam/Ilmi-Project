using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Ilmi.Modules.Notifications.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedNotificationTemplates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "notifications",
                table: "notification_templates",
                columns: new[] { "code", "category", "created_at", "description", "is_active", "shows_in_app", "updated_at" },
                values: new object[,]
                {
                    { "MSG001", "Account", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "Self-registration completed (UC002)", true, true, new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "MSG002", "Security", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "Password changed or reset (UC008, Forgot Password)", true, true, new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "MSG003", "Account", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "Dependent account created by a Parent (UC013)", true, true, new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "MSG004", "Account", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "Account linked to a parent (UC014)", true, true, new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { "MSG005", "Account", new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc), "Dependent self-unlinked; sent to the former parents (UC016)", true, true, new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Utc) }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "notifications",
                table: "notification_templates",
                keyColumn: "code",
                keyValue: "MSG001");

            migrationBuilder.DeleteData(
                schema: "notifications",
                table: "notification_templates",
                keyColumn: "code",
                keyValue: "MSG002");

            migrationBuilder.DeleteData(
                schema: "notifications",
                table: "notification_templates",
                keyColumn: "code",
                keyValue: "MSG003");

            migrationBuilder.DeleteData(
                schema: "notifications",
                table: "notification_templates",
                keyColumn: "code",
                keyValue: "MSG004");

            migrationBuilder.DeleteData(
                schema: "notifications",
                table: "notification_templates",
                keyColumn: "code",
                keyValue: "MSG005");
        }
    }
}
