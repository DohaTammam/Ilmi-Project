using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ilmi.Modules.UsersIdentity.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Password login (both steps) and Google/Apple sign-in and registration no longer take a client type, so
    /// user_sessions.client_type and login_audit.client_type become nullable. NULL means "not reported"; existing rows keep their value.
    /// </summary>
    public partial class MakeClientTypeOptional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_user_sessions_client_type",
                schema: "users",
                table: "user_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_login_audit_client_type",
                schema: "users",
                table: "login_audit");

            migrationBuilder.AlterColumn<string>(
                name: "client_type",
                schema: "users",
                table: "user_sessions",
                type: "varchar(6)",
                unicode: false,
                maxLength: 6,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(6)",
                oldUnicode: false,
                oldMaxLength: 6);

            migrationBuilder.AlterColumn<string>(
                name: "client_type",
                schema: "users",
                table: "login_audit",
                type: "varchar(6)",
                unicode: false,
                maxLength: 6,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(6)",
                oldUnicode: false,
                oldMaxLength: 6);

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_sessions_client_type",
                schema: "users",
                table: "user_sessions",
                sql: "[client_type] IS NULL OR [client_type] IN ('Web','Mobile')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_login_audit_client_type",
                schema: "users",
                table: "login_audit",
                sql: "[client_type] IS NULL OR [client_type] IN ('Web','Mobile')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // A NULL client type has no correct value to backfill, so rolling back is refused while such rows exist.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [users].[user_sessions] WHERE [client_type] IS NULL)
   OR EXISTS (SELECT 1 FROM [users].[login_audit] WHERE [client_type] IS NULL)
    THROW 50001, 'MakeClientTypeOptional cannot be rolled back: rows with a NULL client_type exist and no client type can be inferred for them.', 1;");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_sessions_client_type",
                schema: "users",
                table: "user_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_login_audit_client_type",
                schema: "users",
                table: "login_audit");

            migrationBuilder.AlterColumn<string>(
                name: "client_type",
                schema: "users",
                table: "user_sessions",
                type: "varchar(6)",
                unicode: false,
                maxLength: 6,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(6)",
                oldUnicode: false,
                oldMaxLength: 6,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "client_type",
                schema: "users",
                table: "login_audit",
                type: "varchar(6)",
                unicode: false,
                maxLength: 6,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(6)",
                oldUnicode: false,
                oldMaxLength: 6,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_sessions_client_type",
                schema: "users",
                table: "user_sessions",
                sql: "[client_type] IN ('Web','Mobile')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_login_audit_client_type",
                schema: "users",
                table: "login_audit",
                sql: "[client_type] IN ('Web','Mobile')");
        }
    }
}
