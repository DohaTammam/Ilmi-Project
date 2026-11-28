using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Ilmi.Modules.Platform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialPlatform : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "platform");

            migrationBuilder.CreateTable(
                name: "country_calling_codes",
                schema: "platform",
                columns: table => new
                {
                    id = table.Column<short>(type: "smallint", nullable: false),
                    name_en = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    calling_code = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    min_length = table.Column<byte>(type: "tinyint", nullable: false),
                    max_length = table.Column<byte>(type: "tinyint", nullable: false),
                    example = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    is_default = table.Column<bool>(type: "bit", nullable: false),
                    sort_order = table.Column<short>(type: "smallint", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_country_calling_codes", x => x.id);
                    table.CheckConstraint("ck_country_calling_codes_length", "[min_length] <= [max_length]");
                });

            migrationBuilder.CreateTable(
                name: "system_settings",
                schema: "platform",
                columns: table => new
                {
                    setting_key = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    setting_value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    value_type = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    updated_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_settings", x => x.setting_key);
                    table.CheckConstraint("ck_system_settings_value_type", "[value_type] IN ('Int','Duration','Bool','String')");
                });

            migrationBuilder.InsertData(
                schema: "platform",
                table: "system_settings",
                columns: new[] { "setting_key", "created_at", "description", "setting_value", "updated_by_user_id", "updated_at", "value_type" },
                values: new object[,]
                {
                    { "account.pending_activation_minutes", new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Minutes a dependent account may stay in PendingActivation", "10", null, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Duration" },
                    { "add_dependent.lock_minutes", new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Lock time after too many failed Add Dependent attempts, in minutes", "10", null, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Duration" },
                    { "login.lock_minutes", new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Account lock time after too many wrong passwords, in minutes", "10", null, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Duration" },
                    { "login.max_failures", new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Wrong passwords in a row before the account is locked", "5", null, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Int" },
                    { "otp.expiry_seconds", new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "How long an OTP code is valid, in seconds", "180", null, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Duration" },
                    { "otp.lock_minutes", new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Lock time after too many wrong OTP codes, in minutes", "10", null, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Duration" },
                    { "otp.max_resends", new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "How many times an OTP code may be resent", "3", null, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Int" },
                    { "session.mobile_timeout_seconds", new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Sliding session lifetime on mobile, in seconds (default one year)", "31536000", null, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Duration" },
                    { "session.web_timeout_seconds", new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Sliding session lifetime on the web, in seconds (default one year)", "31536000", null, new DateTime(2026, 11, 28, 0, 0, 0, 0, DateTimeKind.Utc), "Duration" }
                });

            migrationBuilder.CreateIndex(
                name: "ux_country_calling_codes_default",
                schema: "platform",
                table: "country_calling_codes",
                column: "is_default",
                unique: true,
                filter: "[is_default] = 1");

            migrationBuilder.CreateIndex(
                name: "ux_country_calling_codes_name_en",
                schema: "platform",
                table: "country_calling_codes",
                column: "name_en",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "country_calling_codes",
                schema: "platform");

            migrationBuilder.DropTable(
                name: "system_settings",
                schema: "platform");
        }
    }
}
