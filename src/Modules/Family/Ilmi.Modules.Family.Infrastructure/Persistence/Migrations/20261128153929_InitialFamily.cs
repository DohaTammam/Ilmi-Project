using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ilmi.Modules.Family.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialFamily : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "family");

            migrationBuilder.CreateTable(
                name: "family_links",
                schema: "family",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    guardian_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    dependent_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    status = table.Column<string>(type: "varchar(8)", unicode: false, maxLength: 8, nullable: false),
                    link_method = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    linked_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    unlinked_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    unlinked_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    unlink_reason = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_family_links", x => x.id);
                    table.CheckConstraint("ck_family_links_link_method", "[link_method] IN ('Created','QrScan','ManualCode')");
                    table.CheckConstraint("ck_family_links_not_self", "[guardian_user_id] <> [dependent_user_id]");
                    table.CheckConstraint("ck_family_links_status", "[status] IN ('Active','Unlinked')");
                    table.CheckConstraint("ck_family_links_unlink_reason", "[unlink_reason] IS NULL OR [unlink_reason] IN ('GuardianUnlinked','SelfUnlinked')");
                    table.CheckConstraint("ck_family_links_unlinked_at", "([status] = 'Active' AND [unlinked_at] IS NULL) OR ([status] = 'Unlinked' AND [unlinked_at] IS NOT NULL)");
                });

            migrationBuilder.CreateIndex(
                name: "ix_family_links_dependent_status",
                schema: "family",
                table: "family_links",
                columns: new[] { "dependent_user_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_family_links_guardian_status",
                schema: "family",
                table: "family_links",
                columns: new[] { "guardian_user_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_family_links_active_pair",
                schema: "family",
                table: "family_links",
                columns: new[] { "guardian_user_id", "dependent_user_id" },
                unique: true,
                filter: "[status] = 'Active'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "family_links",
                schema: "family");
        }
    }
}
