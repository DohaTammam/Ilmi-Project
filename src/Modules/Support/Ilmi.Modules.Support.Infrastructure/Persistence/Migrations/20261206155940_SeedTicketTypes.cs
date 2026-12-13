using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Ilmi.Modules.Support.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedTicketTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "support",
                table: "ticket_types",
                columns: new[] { "id", "code", "is_active", "name_ar", "name_en", "sort_order" },
                values: new object[,]
                {
                    { (short)1, "Feedback", true, "الملاحظات", "Feedback", (short)1 },
                    { (short)2, "BugReport", true, "إبلاغ عن مشكلة تقنية", "Bug Report", (short)2 },
                    { (short)3, "Inquiry", true, "استفسار", "Inquiry", (short)3 },
                    { (short)4, "Complaint", true, "الشكاوى", "Complaints", (short)4 },
                    { (short)5, "Other", true, "اخرى", "Other", (short)5 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "support",
                table: "ticket_types",
                keyColumn: "id",
                keyValue: (short)1);

            migrationBuilder.DeleteData(
                schema: "support",
                table: "ticket_types",
                keyColumn: "id",
                keyValue: (short)2);

            migrationBuilder.DeleteData(
                schema: "support",
                table: "ticket_types",
                keyColumn: "id",
                keyValue: (short)3);

            migrationBuilder.DeleteData(
                schema: "support",
                table: "ticket_types",
                keyColumn: "id",
                keyValue: (short)4);

            migrationBuilder.DeleteData(
                schema: "support",
                table: "ticket_types",
                keyColumn: "id",
                keyValue: (short)5);
        }
    }
}
