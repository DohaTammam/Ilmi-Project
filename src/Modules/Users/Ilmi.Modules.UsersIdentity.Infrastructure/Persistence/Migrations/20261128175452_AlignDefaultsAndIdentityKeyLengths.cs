using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ilmi.Modules.UsersIdentity.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlignDefaultsAndIdentityKeyLengths : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // AlignWithDbReferenceRev3 added NOT NULL columns to existing tables, so SQL Server was given placeholder defaults
            // ('', 0, the empty GUID, 0001-01-01). Neither the model nor the approved design has them: the application always supplies
            // these values. Drop exactly these constraints (looked up by column, because their names are system generated).
            migrationBuilder.Sql(@"
DECLARE @targets TABLE (t sysname, c sysname);
INSERT @targets VALUES
 ('external_user_profiles','life_stage'), ('external_user_profiles','mobile_country_id'), ('external_user_profiles','mobile_e164'),
 ('external_user_profiles','mobile_national_number'), ('external_user_profiles','terms_accepted_by_user_id'), ('external_user_profiles','terms_version'),
 ('login_audit','client_type'), ('rules','user_type'), ('user_sessions','expires_at'), ('user_sessions','last_used_at'),
 ('users','email'), ('users','normalized_email'), ('users','normalized_user_name'), ('users','user_name'), ('users','user_type'),
 ('verification_lockouts','scope');
DECLARE @sql nvarchar(max) = N'';
SELECT @sql += N'ALTER TABLE [users].[' + x.t + N'] DROP CONSTRAINT [' + d.name + N'];' + CHAR(10)
FROM @targets x
JOIN sys.tables tb ON tb.name = x.t AND SCHEMA_NAME(tb.schema_id) = 'users'
JOIN sys.columns col ON col.object_id = tb.object_id AND col.name = x.c
JOIN sys.default_constraints d ON d.parent_object_id = tb.object_id AND d.parent_column_id = col.column_id;
EXEC sp_executesql @sql;");
            // Primary-key columns cannot be altered in place: drop both Identity keys, alter, recreate (below).
            migrationBuilder.DropPrimaryKey(name: "PK_user_tokens", schema: "users", table: "user_tokens");
            migrationBuilder.DropPrimaryKey(name: "PK_user_logins", schema: "users", table: "user_logins");


            migrationBuilder.AlterColumn<string>(
                name: "name",
                schema: "users",
                table: "user_tokens",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "login_provider",
                schema: "users",
                table: "user_tokens",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "provider_key",
                schema: "users",
                table: "user_logins",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "login_provider",
                schema: "users",
                table: "user_logins",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<byte>(
                name: "resend_count",
                schema: "users",
                table: "otp_challenges",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0,
                oldClrType: typeof(byte),
                oldType: "tinyint");

            migrationBuilder.AlterColumn<byte>(
                name: "attempt_count",
                schema: "users",
                table: "otp_challenges",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0,
                oldClrType: typeof(byte),
                oldType: "tinyint");

            migrationBuilder.AddPrimaryKey(name: "PK_user_tokens", schema: "users", table: "user_tokens", columns: new[] { "user_id", "login_provider", "name" });
            migrationBuilder.AddPrimaryKey(name: "PK_user_logins", schema: "users", table: "user_logins", columns: new[] { "login_provider", "provider_key" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Primary-key columns cannot be altered in place: drop both Identity keys, alter, recreate (below).
            migrationBuilder.DropPrimaryKey(name: "PK_user_tokens", schema: "users", table: "user_tokens");
            migrationBuilder.DropPrimaryKey(name: "PK_user_logins", schema: "users", table: "user_logins");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                schema: "users",
                table: "user_tokens",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "login_provider",
                schema: "users",
                table: "user_tokens",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "provider_key",
                schema: "users",
                table: "user_logins",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "login_provider",
                schema: "users",
                table: "user_logins",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<byte>(
                name: "resend_count",
                schema: "users",
                table: "otp_challenges",
                type: "tinyint",
                nullable: false,
                oldClrType: typeof(byte),
                oldType: "tinyint",
                oldDefaultValue: (byte)0);

            migrationBuilder.AlterColumn<byte>(
                name: "attempt_count",
                schema: "users",
                table: "otp_challenges",
                type: "tinyint",
                nullable: false,
                oldClrType: typeof(byte),
                oldType: "tinyint",
                oldDefaultValue: (byte)0);

            migrationBuilder.AddPrimaryKey(name: "PK_user_tokens", schema: "users", table: "user_tokens", columns: new[] { "user_id", "login_provider", "name" });
            migrationBuilder.AddPrimaryKey(name: "PK_user_logins", schema: "users", table: "user_logins", columns: new[] { "login_provider", "provider_key" });
        }
    }
}
