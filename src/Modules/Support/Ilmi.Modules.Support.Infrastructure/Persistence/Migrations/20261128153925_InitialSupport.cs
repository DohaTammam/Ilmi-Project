using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ilmi.Modules.Support.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "support");

            migrationBuilder.CreateSequence<int>(
                name: "ticket_number_seq",
                schema: "support",
                startValue: 10000L,
                minValue: 10000L,
                maxValue: 99999L);

            migrationBuilder.CreateTable(
                name: "ticket_statuses",
                schema: "support",
                columns: table => new
                {
                    code = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    sort_order = table.Column<short>(type: "smallint", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ticket_statuses", x => x.code);
                });

            migrationBuilder.CreateTable(
                name: "ticket_types",
                schema: "support",
                columns: table => new
                {
                    id = table.Column<short>(type: "smallint", nullable: false),
                    code = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    sort_order = table.Column<short>(type: "smallint", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ticket_types", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "support_tickets",
                schema: "support",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ticket_number = table.Column<int>(type: "int", nullable: false, defaultValueSql: "NEXT VALUE FOR [support].[ticket_number_seq]"),
                    ticket_type_id = table.Column<short>(type: "smallint", nullable: false),
                    status_code = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false, defaultValueSql: "'Submitted'"),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    first_name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    last_name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    mobile_country_id = table.Column<short>(type: "smallint", nullable: false),
                    mobile_national_number = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    description = table.Column<string>(type: "nvarchar(2500)", maxLength: 2500, nullable: false),
                    submitted_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    updated_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_support_tickets", x => x.id);
                    table.CheckConstraint("ck_support_tickets_first_name", "[first_name] COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^A-Za-zء-ي ]%'");
                    table.CheckConstraint("ck_support_tickets_last_name", "[last_name] COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^A-Za-zء-ي ]%'");
                    table.CheckConstraint("ck_support_tickets_ticket_number", "[ticket_number] BETWEEN 10000 AND 99999");
                    table.ForeignKey(
                        name: "FK_support_tickets_ticket_statuses_status_code",
                        column: x => x.status_code,
                        principalSchema: "support",
                        principalTable: "ticket_statuses",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_support_tickets_ticket_types_ticket_type_id",
                        column: x => x.ticket_type_id,
                        principalSchema: "support",
                        principalTable: "ticket_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ticket_attachments",
                schema: "support",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ticket_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    attachment_no = table.Column<byte>(type: "tinyint", nullable: false),
                    file_name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    file_extension = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    content_type = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    size_bytes = table.Column<int>(type: "int", nullable: false),
                    sha256 = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    storage_key = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ticket_attachments", x => x.id);
                    table.CheckConstraint("ck_ticket_attachments_attachment_no", "[attachment_no] BETWEEN 1 AND 5");
                    table.CheckConstraint("ck_ticket_attachments_file_extension", "[file_extension] IN ('jpg','jpeg','png','pdf','pptx','doc','docx')");
                    table.CheckConstraint("ck_ticket_attachments_size_bytes", "[size_bytes] <= 3145728");
                    table.ForeignKey(
                        name: "FK_ticket_attachments_support_tickets_ticket_id",
                        column: x => x.ticket_id,
                        principalSchema: "support",
                        principalTable: "support_tickets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "support",
                table: "ticket_statuses",
                columns: new[] { "code", "is_active", "name_ar", "name_en", "sort_order" },
                values: new object[] { "Submitted", true, "تم الإرسال", "Submitted", (short)1 });

            migrationBuilder.CreateIndex(
                name: "ix_support_tickets_email",
                schema: "support",
                table: "support_tickets",
                column: "email");

            migrationBuilder.CreateIndex(
                name: "ix_support_tickets_status_code",
                schema: "support",
                table: "support_tickets",
                column: "status_code");

            migrationBuilder.CreateIndex(
                name: "ix_support_tickets_ticket_type_id",
                schema: "support",
                table: "support_tickets",
                column: "ticket_type_id");

            migrationBuilder.CreateIndex(
                name: "ix_support_tickets_user_submitted",
                schema: "support",
                table: "support_tickets",
                columns: new[] { "user_id", "submitted_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ux_support_tickets_ticket_number",
                schema: "support",
                table: "support_tickets",
                column: "ticket_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_ticket_attachments_ticket_no",
                schema: "support",
                table: "ticket_attachments",
                columns: new[] { "ticket_id", "attachment_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_ticket_attachments_ticket_sha256",
                schema: "support",
                table: "ticket_attachments",
                columns: new[] { "ticket_id", "sha256" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_ticket_types_code",
                schema: "support",
                table: "ticket_types",
                column: "code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ticket_attachments",
                schema: "support");

            migrationBuilder.DropTable(
                name: "support_tickets",
                schema: "support");

            migrationBuilder.DropTable(
                name: "ticket_statuses",
                schema: "support");

            migrationBuilder.DropTable(
                name: "ticket_types",
                schema: "support");

            migrationBuilder.DropSequence(
                name: "ticket_number_seq",
                schema: "support");
        }
    }
}
