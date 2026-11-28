using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ilmi.Modules.Notifications.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "notifications");

            migrationBuilder.CreateTable(
                name: "notification_templates",
                schema: "notifications",
                columns: table => new
                {
                    code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    category = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    shows_in_app = table.Column<bool>(type: "bit", nullable: false),
                    description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    updated_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_templates", x => x.code);
                    table.CheckConstraint("ck_notification_templates_category", "[category] IN ('Account','Security','Marketing','Newsletter')");
                });

            migrationBuilder.CreateTable(
                name: "push_device_tokens",
                schema: "notifications",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    device_id = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    platform = table.Column<string>(type: "varchar(7)", unicode: false, maxLength: 7, nullable: false),
                    token = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    last_seen_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_push_device_tokens", x => x.id);
                    table.CheckConstraint("ck_push_device_tokens_platform", "[platform] IN ('iOS','Android')");
                });

            migrationBuilder.CreateTable(
                name: "notifications",
                schema: "notifications",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    template_code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    parameters_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    is_read = table.Column<bool>(type: "bit", nullable: false, defaultValueSql: "0"),
                    read_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notifications", x => x.id);
                    table.CheckConstraint("ck_notifications_parameters_json", "[parameters_json] IS NULL OR ISJSON([parameters_json]) = 1");
                    table.ForeignKey(
                        name: "FK_notifications_notification_templates_template_code",
                        column: x => x.template_code,
                        principalSchema: "notifications",
                        principalTable: "notification_templates",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "notification_deliveries",
                schema: "notifications",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    notification_id = table.Column<long>(type: "bigint", nullable: true),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    template_code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    channel = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    recipient_masked = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    payload_encrypted = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    status = table.Column<string>(type: "varchar(8)", unicode: false, maxLength: 8, nullable: false),
                    attempt_count = table.Column<byte>(type: "tinyint", nullable: false, defaultValueSql: "0"),
                    next_attempt_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    sent_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    last_error = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    provider_message_id = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_deliveries", x => x.id);
                    table.CheckConstraint("ck_notification_deliveries_channel", "[channel] IN ('Email','Sms','Push')");
                    table.CheckConstraint("ck_notification_deliveries_status", "[status] IN ('Pending','Sent','Failed')");
                    table.ForeignKey(
                        name: "FK_notification_deliveries_notification_templates_template_code",
                        column: x => x.template_code,
                        principalSchema: "notifications",
                        principalTable: "notification_templates",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_notification_deliveries_notifications_notification_id",
                        column: x => x.notification_id,
                        principalSchema: "notifications",
                        principalTable: "notifications",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_notification_deliveries_notification_id",
                schema: "notifications",
                table: "notification_deliveries",
                column: "notification_id");

            migrationBuilder.CreateIndex(
                name: "ix_notification_deliveries_status_next_attempt",
                schema: "notifications",
                table: "notification_deliveries",
                columns: new[] { "status", "next_attempt_at" });

            migrationBuilder.CreateIndex(
                name: "ix_notification_deliveries_template_code",
                schema: "notifications",
                table: "notification_deliveries",
                column: "template_code");

            migrationBuilder.CreateIndex(
                name: "ix_notification_deliveries_user_created",
                schema: "notifications",
                table: "notification_deliveries",
                columns: new[] { "user_id", "created_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_notifications_template_code",
                schema: "notifications",
                table: "notifications",
                column: "template_code");

            migrationBuilder.CreateIndex(
                name: "ix_notifications_user_created",
                schema: "notifications",
                table: "notifications",
                columns: new[] { "user_id", "created_at" },
                descending: new[] { false, true },
                filter: "[deleted_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_notifications_user_unread",
                schema: "notifications",
                table: "notifications",
                column: "user_id",
                filter: "[is_read] = 0 AND [deleted_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_push_device_tokens_token",
                schema: "notifications",
                table: "push_device_tokens",
                column: "token");

            migrationBuilder.CreateIndex(
                name: "ux_push_device_tokens_user_device",
                schema: "notifications",
                table: "push_device_tokens",
                columns: new[] { "user_id", "device_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "notification_deliveries",
                schema: "notifications");

            migrationBuilder.DropTable(
                name: "push_device_tokens",
                schema: "notifications");

            migrationBuilder.DropTable(
                name: "notifications",
                schema: "notifications");

            migrationBuilder.DropTable(
                name: "notification_templates",
                schema: "notifications");
        }
    }
}
