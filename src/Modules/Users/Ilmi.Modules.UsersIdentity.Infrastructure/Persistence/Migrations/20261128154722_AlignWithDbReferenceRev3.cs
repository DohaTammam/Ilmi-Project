using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ilmi.Modules.UsersIdentity.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlignWithDbReferenceRev3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Safety guard. This migration moves the mobile number from the account to the External profile (keyed by a country id),
            // replaces user_kind/user_type with user_type/life_stage, turns the Rule assignment into one current Rule, and drops the obsolete
            // columns and tables. Existing accounts cannot be converted automatically (a "+1" calling code does not identify a country),
            // so instead of silently losing data the migration stops while any account exists.
            migrationBuilder.Sql(
                "IF OBJECT_ID(N'[users].[AspNetUsers]', N'U') IS NOT NULL AND EXISTS (SELECT 1 FROM [users].[AspNetUsers]) " +
                "THROW 51000, 'Migration AlignWithDbReferenceRev3 cannot convert existing accounts automatically. Export or clear the users data first, then run it again.', 1;");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                schema: "users",
                table: "AspNetRoleClaims");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                schema: "users",
                table: "AspNetUserClaims");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                schema: "users",
                table: "AspNetUserRoles");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                schema: "users",
                table: "AspNetUserRoles");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_AspNetUsers_CreatedBy",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_AspNetUsers_UpdatedBy",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                schema: "users",
                table: "AspNetUserTokens");

            migrationBuilder.DropForeignKey(
                name: "FK_external_users_AspNetUsers_user_id_user_kind",
                schema: "users",
                table: "external_users");

            migrationBuilder.DropForeignKey(
                name: "FK_external_users_avatars_avatar_id",
                schema: "users",
                table: "external_users");

            migrationBuilder.DropForeignKey(
                name: "FK_internal_users_AspNetUsers_user_id_user_kind",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropForeignKey(
                name: "FK_login_audit_AspNetUsers_user_id",
                schema: "users",
                table: "login_audit");

            migrationBuilder.DropForeignKey(
                name: "FK_otp_challenges_AspNetUsers_initiated_by_user_id",
                schema: "users",
                table: "otp_challenges");

            migrationBuilder.DropForeignKey(
                name: "FK_otp_challenges_AspNetUsers_user_id",
                schema: "users",
                table: "otp_challenges");

            migrationBuilder.DropForeignKey(
                name: "FK_quick_login_registrations_AspNetUsers_user_id",
                schema: "users",
                table: "quick_login_registrations");

            migrationBuilder.DropForeignKey(
                name: "FK_user_accessibility_needs_AspNetUsers_user_id",
                schema: "users",
                table: "user_accessibility_needs");

            migrationBuilder.DropForeignKey(
                name: "FK_user_rule_assignments_AspNetUsers_assigned_by",
                schema: "users",
                table: "user_rule_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_user_rule_assignments_AspNetUsers_user_id",
                schema: "users",
                table: "user_rule_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_user_rule_history_AspNetUsers_changed_by",
                schema: "users",
                table: "user_rule_history");

            migrationBuilder.DropForeignKey(
                name: "FK_user_rule_history_AspNetUsers_user_id",
                schema: "users",
                table: "user_rule_history");

            migrationBuilder.DropForeignKey(
                name: "FK_user_sessions_AspNetUsers_user_id",
                schema: "users",
                table: "user_sessions");

            migrationBuilder.DropForeignKey(
                name: "FK_user_settings_AspNetUsers_user_id",
                schema: "users",
                table: "user_settings");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins",
                schema: "users");

            migrationBuilder.DropPrimaryKey(
                name: "PK_verification_lockouts",
                schema: "users",
                table: "verification_lockouts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_verification_lockouts_purpose",
                schema: "users",
                table: "verification_lockouts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_sessions_revoked_reason",
                schema: "users",
                table: "user_sessions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_user_rule_assignments",
                schema: "users",
                table: "user_rule_assignments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_quick_login_disabled_reason",
                schema: "users",
                table: "quick_login_registrations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_quick_login_state",
                schema: "users",
                table: "quick_login_registrations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_otp_challenges_channel",
                schema: "users",
                table: "otp_challenges");

            migrationBuilder.DropCheckConstraint(
                name: "ck_otp_challenges_purpose",
                schema: "users",
                table: "otp_challenges");

            migrationBuilder.DropCheckConstraint(
                name: "ck_login_audit_outcome",
                schema: "users",
                table: "login_audit");

            migrationBuilder.DropIndex(
                name: "IX_internal_users_user_id_user_kind",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_internal_users_user_kind",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropPrimaryKey(
                name: "PK_external_users",
                schema: "users",
                table: "external_users");

            migrationBuilder.DropIndex(
                name: "IX_external_users_user_id_user_kind",
                schema: "users",
                table: "external_users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_external_users_gender",
                schema: "users",
                table: "external_users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_external_users_qr_code",
                schema: "users",
                table: "external_users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_external_users_user_kind",
                schema: "users",
                table: "external_users");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetUserTokens",
                schema: "users",
                table: "AspNetUserTokens");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_AspNetUsers_Id_UserKind",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetUsers",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "UserNameIndex",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "ux_users_mobile",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "ux_users_normalized_email",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_account_status",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_kind_profile",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_pending_activation_expiry",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_user_kind",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_user_type",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetUserRoles",
                schema: "users",
                table: "AspNetUserRoles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetUserClaims",
                schema: "users",
                table: "AspNetUserClaims");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetRoles",
                schema: "users",
                table: "AspNetRoles");

            migrationBuilder.DropIndex(
                name: "RoleNameIndex",
                schema: "users",
                table: "AspNetRoles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AspNetRoleClaims",
                schema: "users",
                table: "AspNetRoleClaims");

            migrationBuilder.DropColumn(
                name: "MobileUniquenessKey",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "purpose",
                schema: "users",
                table: "verification_lockouts");

            migrationBuilder.DropColumn(
                name: "created_by",
                schema: "users",
                table: "user_settings");

            migrationBuilder.DropColumn(
                name: "email_notifications_enabled",
                schema: "users",
                table: "user_settings");

            migrationBuilder.DropColumn(
                name: "updated_by",
                schema: "users",
                table: "user_settings");

            migrationBuilder.DropColumn(
                name: "is_age_based",
                schema: "users",
                table: "rules");

            migrationBuilder.DropColumn(
                name: "is_staff",
                schema: "users",
                table: "rules");

            migrationBuilder.DropColumn(
                name: "channel",
                schema: "users",
                table: "otp_challenges");

            migrationBuilder.DropColumn(
                name: "row_version",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropColumn(
                name: "user_kind",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropColumn(
                name: "notify_ilmi_special_needs",
                schema: "users",
                table: "external_users");

            migrationBuilder.DropColumn(
                name: "receive_newsletter",
                schema: "users",
                table: "external_users");

            migrationBuilder.DropColumn(
                name: "user_kind",
                schema: "users",
                table: "external_users");

            migrationBuilder.DropColumn(
                name: "MobileCountryCode",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "MobileNationalNumber",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "UserKind",
                schema: "users",
                table: "AspNetUsers");

            migrationBuilder.RenameTable(
                name: "external_users",
                schema: "users",
                newName: "external_user_profiles",
                newSchema: "users");

            migrationBuilder.RenameTable(
                name: "AspNetUserTokens",
                schema: "users",
                newName: "user_tokens",
                newSchema: "users");

            migrationBuilder.RenameTable(
                name: "AspNetUsers",
                schema: "users",
                newName: "users",
                newSchema: "users");

            migrationBuilder.RenameTable(
                name: "AspNetUserRoles",
                schema: "users",
                newName: "user_roles",
                newSchema: "users");

            migrationBuilder.RenameTable(
                name: "AspNetUserClaims",
                schema: "users",
                newName: "user_claims",
                newSchema: "users");

            migrationBuilder.RenameTable(
                name: "AspNetRoles",
                schema: "users",
                newName: "roles",
                newSchema: "users");

            migrationBuilder.RenameTable(
                name: "AspNetRoleClaims",
                schema: "users",
                newName: "role_claims",
                newSchema: "users");

            migrationBuilder.RenameColumn(
                name: "changed_by",
                schema: "users",
                table: "user_rule_history",
                newName: "changed_by_user_id");

            migrationBuilder.RenameIndex(
                name: "IX_user_rule_history_changed_by",
                schema: "users",
                table: "user_rule_history",
                newName: "IX_user_rule_history_changed_by_user_id");

            migrationBuilder.RenameColumn(
                name: "assigned_by",
                schema: "users",
                table: "user_rule_assignments",
                newName: "assigned_by_user_id");

            migrationBuilder.RenameIndex(
                name: "IX_user_rule_assignments_assigned_by",
                schema: "users",
                table: "user_rule_assignments",
                newName: "ix_user_rule_assignments_assigned_by");

            migrationBuilder.RenameIndex(
                name: "IX_user_accessibility_needs_disability_type_id",
                schema: "users",
                table: "user_accessibility_needs",
                newName: "ix_user_accessibility_needs_disability_type_id");

            migrationBuilder.RenameColumn(
                name: "disabled_reason",
                schema: "users",
                table: "quick_login_registrations",
                newName: "revoked_reason");

            migrationBuilder.RenameColumn(
                name: "disabled_at",
                schema: "users",
                table: "quick_login_registrations",
                newName: "revoked_at");

            migrationBuilder.RenameIndex(
                name: "IX_quick_login_registrations_user_id",
                schema: "users",
                table: "quick_login_registrations",
                newName: "ix_quick_login_user_id");

            migrationBuilder.RenameIndex(
                name: "IX_otp_challenges_user_id",
                schema: "users",
                table: "otp_challenges",
                newName: "ix_otp_challenges_user_id");

            migrationBuilder.RenameIndex(
                name: "IX_otp_challenges_initiated_by_user_id",
                schema: "users",
                table: "otp_challenges",
                newName: "ix_otp_challenges_initiated_by_user_id");

            migrationBuilder.RenameIndex(
                name: "ux_external_users_qr_code",
                schema: "users",
                table: "external_user_profiles",
                newName: "ux_external_user_profiles_qr_code");

            migrationBuilder.RenameIndex(
                name: "IX_external_users_avatar_id",
                schema: "users",
                table: "external_user_profiles",
                newName: "ix_external_user_profiles_avatar_id");

            migrationBuilder.RenameColumn(
                name: "Value",
                schema: "users",
                table: "user_tokens",
                newName: "value");

            migrationBuilder.RenameColumn(
                name: "Name",
                schema: "users",
                table: "user_tokens",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "LoginProvider",
                schema: "users",
                table: "user_tokens",
                newName: "login_provider");

            migrationBuilder.RenameColumn(
                name: "UserId",
                schema: "users",
                table: "user_tokens",
                newName: "user_id");

            migrationBuilder.RenameColumn(
                name: "Email",
                schema: "users",
                table: "users",
                newName: "email");

            migrationBuilder.RenameColumn(
                name: "Id",
                schema: "users",
                table: "users",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UserType",
                schema: "users",
                table: "users",
                newName: "user_type");

            migrationBuilder.RenameColumn(
                name: "UserName",
                schema: "users",
                table: "users",
                newName: "user_name");

            migrationBuilder.RenameColumn(
                name: "UpdatedOn",
                schema: "users",
                table: "users",
                newName: "updated_at");

            migrationBuilder.RenameColumn(
                name: "UpdatedBy",
                schema: "users",
                table: "users",
                newName: "updated_by_user_id");

            migrationBuilder.RenameColumn(
                name: "TwoFactorEnabled",
                schema: "users",
                table: "users",
                newName: "two_factor_enabled");

            migrationBuilder.RenameColumn(
                name: "SecurityStamp",
                schema: "users",
                table: "users",
                newName: "security_stamp");

            migrationBuilder.RenameColumn(
                name: "RowVersion",
                schema: "users",
                table: "users",
                newName: "row_version");

            migrationBuilder.RenameColumn(
                name: "PhoneNumberConfirmed",
                schema: "users",
                table: "users",
                newName: "phone_number_confirmed");

            migrationBuilder.RenameColumn(
                name: "PhoneNumber",
                schema: "users",
                table: "users",
                newName: "phone_number");

            migrationBuilder.RenameColumn(
                name: "PasswordHash",
                schema: "users",
                table: "users",
                newName: "password_hash");

            migrationBuilder.RenameColumn(
                name: "NormalizedUserName",
                schema: "users",
                table: "users",
                newName: "normalized_user_name");

            migrationBuilder.RenameColumn(
                name: "NormalizedEmail",
                schema: "users",
                table: "users",
                newName: "normalized_email");

            migrationBuilder.RenameColumn(
                name: "LockoutEnd",
                schema: "users",
                table: "users",
                newName: "lockout_end");

            migrationBuilder.RenameColumn(
                name: "LockoutEnabled",
                schema: "users",
                table: "users",
                newName: "lockout_enabled");

            migrationBuilder.RenameColumn(
                name: "LastName",
                schema: "users",
                table: "users",
                newName: "last_name");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                schema: "users",
                table: "users",
                newName: "is_active");

            migrationBuilder.RenameColumn(
                name: "FirstName",
                schema: "users",
                table: "users",
                newName: "first_name");

            migrationBuilder.RenameColumn(
                name: "EmailConfirmed",
                schema: "users",
                table: "users",
                newName: "email_confirmed");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                schema: "users",
                table: "users",
                newName: "created_by_user_id");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                schema: "users",
                table: "users",
                newName: "created_at");

            migrationBuilder.RenameColumn(
                name: "ConcurrencyStamp",
                schema: "users",
                table: "users",
                newName: "concurrency_stamp");

            migrationBuilder.RenameColumn(
                name: "AccountStatus",
                schema: "users",
                table: "users",
                newName: "account_status");

            migrationBuilder.RenameColumn(
                name: "AccessFailedCount",
                schema: "users",
                table: "users",
                newName: "access_failed_count");

            migrationBuilder.RenameColumn(
                name: "PendingActivationExpiresAt",
                schema: "users",
                table: "users",
                newName: "password_changed_at");

            migrationBuilder.RenameIndex(
                name: "IX_AspNetUsers_UpdatedBy",
                schema: "users",
                table: "users",
                newName: "IX_users_updated_by_user_id");

            migrationBuilder.RenameIndex(
                name: "IX_AspNetUsers_CreatedBy",
                schema: "users",
                table: "users",
                newName: "IX_users_created_by_user_id");

            migrationBuilder.RenameColumn(
                name: "RoleId",
                schema: "users",
                table: "user_roles",
                newName: "role_id");

            migrationBuilder.RenameColumn(
                name: "UserId",
                schema: "users",
                table: "user_roles",
                newName: "user_id");

            migrationBuilder.RenameIndex(
                name: "IX_AspNetUserRoles_RoleId",
                schema: "users",
                table: "user_roles",
                newName: "IX_user_roles_role_id");

            migrationBuilder.RenameColumn(
                name: "Id",
                schema: "users",
                table: "user_claims",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "UserId",
                schema: "users",
                table: "user_claims",
                newName: "user_id");

            migrationBuilder.RenameColumn(
                name: "ClaimValue",
                schema: "users",
                table: "user_claims",
                newName: "claim_value");

            migrationBuilder.RenameColumn(
                name: "ClaimType",
                schema: "users",
                table: "user_claims",
                newName: "claim_type");

            migrationBuilder.RenameIndex(
                name: "IX_AspNetUserClaims_UserId",
                schema: "users",
                table: "user_claims",
                newName: "IX_user_claims_user_id");

            migrationBuilder.RenameColumn(
                name: "Name",
                schema: "users",
                table: "roles",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Id",
                schema: "users",
                table: "roles",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "NormalizedName",
                schema: "users",
                table: "roles",
                newName: "normalized_name");

            migrationBuilder.RenameColumn(
                name: "ConcurrencyStamp",
                schema: "users",
                table: "roles",
                newName: "concurrency_stamp");

            migrationBuilder.RenameColumn(
                name: "Id",
                schema: "users",
                table: "role_claims",
                newName: "id");

            migrationBuilder.RenameColumn(
                name: "RoleId",
                schema: "users",
                table: "role_claims",
                newName: "role_id");

            migrationBuilder.RenameColumn(
                name: "ClaimValue",
                schema: "users",
                table: "role_claims",
                newName: "claim_value");

            migrationBuilder.RenameColumn(
                name: "ClaimType",
                schema: "users",
                table: "role_claims",
                newName: "claim_type");

            migrationBuilder.RenameIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                schema: "users",
                table: "role_claims",
                newName: "IX_role_claims_role_id");

            migrationBuilder.AlterColumn<string>(
                name: "scope_key",
                schema: "users",
                table: "verification_lockouts",
                type: "varchar(64)",
                unicode: false,
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(100)",
                oldUnicode: false,
                oldMaxLength: 100);

            migrationBuilder.AddColumn<string>(
                name: "scope",
                schema: "users",
                table: "verification_lockouts",
                type: "varchar(20)",
                unicode: false,
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                schema: "users",
                table: "verification_lockouts",
                type: "datetime2(3)",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "updated_at",
                schema: "users",
                table: "user_settings",
                type: "datetime2(3)",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                schema: "users",
                table: "user_settings",
                type: "datetime2(3)",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)");

            migrationBuilder.AddColumn<bool>(
                name: "marketing_emails_opt_in",
                schema: "users",
                table: "user_settings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "newsletter_opt_in",
                schema: "users",
                table: "user_settings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<DateTime>(
                name: "last_used_at",
                schema: "users",
                table: "user_sessions",
                type: "datetime2(3)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "expires_at",
                schema: "users",
                table: "user_sessions",
                type: "datetime2(3)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                schema: "users",
                table: "user_accessibility_needs",
                type: "datetime2(3)",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)");

            migrationBuilder.AlterColumn<short>(
                name: "sort_order",
                schema: "users",
                table: "rules",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(byte),
                oldType: "tinyint");

            migrationBuilder.AddColumn<byte>(
                name: "age_from",
                schema: "users",
                table: "rules",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "age_to",
                schema: "users",
                table: "rules",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "user_type",
                schema: "users",
                table: "rules",
                type: "varchar(8)",
                unicode: false,
                maxLength: 8,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "target_email",
                schema: "users",
                table: "otp_challenges",
                type: "nvarchar(254)",
                maxLength: 254,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(250)",
                oldMaxLength: 250);

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                schema: "users",
                table: "otp_challenges",
                type: "datetime2(3)",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)");

            migrationBuilder.AlterColumn<string>(
                name: "outcome",
                schema: "users",
                table: "login_audit",
                type: "varchar(30)",
                unicode: false,
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(25)",
                oldUnicode: false,
                oldMaxLength: 25);

            migrationBuilder.AddColumn<string>(
                name: "client_type",
                schema: "users",
                table: "login_audit",
                type: "varchar(6)",
                unicode: false,
                maxLength: 6,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "email_masked",
                schema: "users",
                table: "login_audit",
                type: "nvarchar(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ip_address",
                schema: "users",
                table: "login_audit",
                type: "varchar(45)",
                unicode: false,
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "avatar_id",
                schema: "users",
                table: "internal_users",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "mobile_phone",
                schema: "users",
                table: "internal_users",
                type: "varchar(16)",
                unicode: false,
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                schema: "users",
                table: "internal_users",
                type: "datetime2(3)",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by_user_id",
                schema: "users",
                table: "internal_users",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<short>(
                name: "sort_order",
                schema: "users",
                table: "disability_types",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(byte),
                oldType: "tinyint");

            migrationBuilder.AlterColumn<short>(
                name: "sort_order",
                schema: "users",
                table: "avatars",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(byte),
                oldType: "tinyint");

            migrationBuilder.AlterColumn<string>(
                name: "qr_code",
                schema: "users",
                table: "external_user_profiles",
                type: "char(10)",
                nullable: false,
                collation: "Latin1_General_100_BIN2",
                oldClrType: typeof(string),
                oldType: "char(10)",
                oldCollation: "Latin1_General_BIN");

            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                schema: "users",
                table: "external_user_profiles",
                type: "datetime2(3)",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<string>(
                name: "life_stage",
                schema: "users",
                table: "external_user_profiles",
                type: "varchar(5)",
                unicode: false,
                maxLength: 5,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<short>(
                name: "mobile_country_id",
                schema: "users",
                table: "external_user_profiles",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.AddColumn<string>(
                name: "mobile_e164",
                schema: "users",
                table: "external_user_profiles",
                type: "varchar(16)",
                unicode: false,
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "mobile_national_number",
                schema: "users",
                table: "external_user_profiles",
                type: "varchar(15)",
                unicode: false,
                maxLength: 15,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "terms_accepted_by_user_id",
                schema: "users",
                table: "external_user_profiles",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "terms_version",
                schema: "users",
                table: "external_user_profiles",
                type: "varchar(20)",
                unicode: false,
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                schema: "users",
                table: "external_user_profiles",
                type: "datetime2(3)",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AlterColumn<string>(
                name: "email",
                schema: "users",
                table: "users",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "user_type",
                schema: "users",
                table: "users",
                type: "varchar(8)",
                unicode: false,
                maxLength: 8,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "varchar(5)",
                oldUnicode: false,
                oldMaxLength: 5,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "user_name",
                schema: "users",
                table: "users",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "updated_at",
                schema: "users",
                table: "users",
                type: "datetime2(3)",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)");

            migrationBuilder.AlterColumn<string>(
                name: "normalized_user_name",
                schema: "users",
                table: "users",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "normalized_email",
                schema: "users",
                table: "users",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "is_active",
                schema: "users",
                table: "users",
                type: "bit",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "bit");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                schema: "users",
                table: "users",
                type: "datetime2(3)",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)");

            migrationBuilder.AlterColumn<string>(
                name: "account_status",
                schema: "users",
                table: "users",
                type: "varchar(17)",
                unicode: false,
                maxLength: 17,
                nullable: false,
                defaultValueSql: "'Active'",
                oldClrType: typeof(string),
                oldType: "varchar(17)",
                oldUnicode: false,
                oldMaxLength: 17);

            migrationBuilder.AddColumn<DateTime>(
                name: "activation_expires_at",
                schema: "users",
                table: "users",
                type: "datetime2(3)",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_verification_lockouts",
                schema: "users",
                table: "verification_lockouts",
                columns: new[] { "scope", "scope_key" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_user_rule_assignments",
                schema: "users",
                table: "user_rule_assignments",
                column: "user_id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_external_user_profiles",
                schema: "users",
                table: "external_user_profiles",
                column: "user_id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_user_tokens",
                schema: "users",
                table: "user_tokens",
                columns: new[] { "user_id", "login_provider", "name" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_users",
                schema: "users",
                table: "users",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_user_roles",
                schema: "users",
                table: "user_roles",
                columns: new[] { "user_id", "role_id" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_user_claims",
                schema: "users",
                table: "user_claims",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_roles",
                schema: "users",
                table: "roles",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_role_claims",
                schema: "users",
                table: "role_claims",
                column: "id");

            migrationBuilder.CreateTable(
                name: "user_logins",
                schema: "users",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    provider_key = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    provider_email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    is_private_relay = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    last_used_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    provider_display_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_logins", x => new { x.login_provider, x.provider_key });
                    table.CheckConstraint("ck_user_logins_provider", "[login_provider] IN ('Google','Apple')");
                    table.ForeignKey(
                        name: "FK_user_logins_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "users",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "disability_types",
                keyColumn: "id",
                keyValue: (short)1,
                columns: new[] { "code", "sort_order" },
                values: new object[] { "UnableToWalk", (short)1 });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "disability_types",
                keyColumn: "id",
                keyValue: (short)2,
                columns: new[] { "code", "sort_order" },
                values: new object[] { "UnableToWalkLongDistances", (short)2 });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "disability_types",
                keyColumn: "id",
                keyValue: (short)3,
                columns: new[] { "code", "sort_order" },
                values: new object[] { "VisualImpairmentBlindness", (short)3 });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "disability_types",
                keyColumn: "id",
                keyValue: (short)4,
                columns: new[] { "code", "sort_order" },
                values: new object[] { "HearingLossDeafness", (short)4 });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "rules",
                keyColumn: "id",
                keyValue: (short)1,
                columns: new[] { "age_from", "age_to", "code", "sort_order", "user_type" },
                values: new object[] { (byte)6, (byte)12, "Child", (short)1, "External" });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "rules",
                keyColumn: "id",
                keyValue: (short)2,
                columns: new[] { "age_from", "age_to", "code", "sort_order", "user_type" },
                values: new object[] { (byte)13, (byte)16, "Teen", (short)2, "External" });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "rules",
                keyColumn: "id",
                keyValue: (short)3,
                columns: new[] { "age_from", "age_to", "code", "sort_order", "user_type" },
                values: new object[] { (byte)17, (byte)120, "Adult", (short)3, "External" });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "rules",
                keyColumn: "id",
                keyValue: (short)4,
                columns: new[] { "age_from", "age_to", "code", "sort_order", "user_type" },
                values: new object[] { null, null, "Parent", (short)4, "External" });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "rules",
                keyColumn: "id",
                keyValue: (short)5,
                columns: new[] { "age_from", "age_to", "code", "sort_order", "user_type" },
                values: new object[] { null, null, "RegistrationOfficer", (short)5, "Internal" });

            migrationBuilder.CreateIndex(
                name: "ix_verification_lockouts_locked_until",
                schema: "users",
                table: "verification_lockouts",
                column: "locked_until");

            migrationBuilder.AddCheckConstraint(
                name: "ck_verification_lockouts_scope",
                schema: "users",
                table: "verification_lockouts",
                sql: "[scope] IN ('OtpEmail','AddDependent')");

            migrationBuilder.CreateIndex(
                name: "ix_user_sessions_expires_at",
                schema: "users",
                table: "user_sessions",
                column: "expires_at");

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_sessions_revoked_reason",
                schema: "users",
                table: "user_sessions",
                sql: "[revoked_reason] IS NULL OR [revoked_reason] IN ('UserLogout','PasswordChanged','SystemRevoked')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_rules_age_range",
                schema: "users",
                table: "rules",
                sql: "([age_from] IS NOT NULL AND [age_to] IS NOT NULL AND [age_from] <= [age_to]) OR ([age_from] IS NULL AND [age_to] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rules_user_type",
                schema: "users",
                table: "rules",
                sql: "[user_type] IN ('External','Internal')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_quick_login_revoked_reason",
                schema: "users",
                table: "quick_login_registrations",
                sql: "[revoked_reason] IS NULL OR [revoked_reason] IN ('UserDisabled','PasswordChanged','ReplacedByOtherUser','SystemRevoked')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_quick_login_state",
                schema: "users",
                table: "quick_login_registrations",
                sql: "([is_enabled] = 1 AND [revoked_at] IS NULL) OR ([is_enabled] = 0 AND [revoked_at] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_otp_challenges_purpose",
                schema: "users",
                table: "otp_challenges",
                sql: "[purpose] IN ('Registration','Login','PasswordReset','DependentCreation','EmailChange')");

            migrationBuilder.CreateIndex(
                name: "ix_login_audit_occurred_at",
                schema: "users",
                table: "login_audit",
                column: "occurred_at");

            migrationBuilder.AddCheckConstraint(
                name: "ck_login_audit_client_type",
                schema: "users",
                table: "login_audit",
                sql: "[client_type] IN ('Web','Mobile')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_login_audit_outcome",
                schema: "users",
                table: "login_audit",
                sql: "[outcome] IN ('Success','InvalidCredentials','InvalidOtp','Locked','Inactive','SocialEmailExists')");

            migrationBuilder.CreateIndex(
                name: "ix_internal_users_avatar_id",
                schema: "users",
                table: "internal_users",
                column: "avatar_id");

            migrationBuilder.CreateIndex(
                name: "ix_internal_users_updated_by_user_id",
                schema: "users",
                table: "internal_users",
                column: "updated_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_external_user_profiles_terms_accepted_by",
                schema: "users",
                table: "external_user_profiles",
                column: "terms_accepted_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ux_external_user_profiles_mobile_e164",
                schema: "users",
                table: "external_user_profiles",
                column: "mobile_e164",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_external_user_profiles_gender",
                schema: "users",
                table: "external_user_profiles",
                sql: "[gender] IS NULL OR [gender] IN ('Male','Female')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_external_user_profiles_life_stage",
                schema: "users",
                table: "external_user_profiles",
                sql: "[life_stage] IN ('Child','Teen','Adult')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_external_user_profiles_mobile_digits",
                schema: "users",
                table: "external_user_profiles",
                sql: "[mobile_national_number] NOT LIKE '%[^0-9]%'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_external_user_profiles_qr_code",
                schema: "users",
                table: "external_user_profiles",
                sql: "LEN([qr_code]) = 10 AND [qr_code] NOT LIKE '%[^0-9A-Z]%'");

            migrationBuilder.CreateIndex(
                name: "ix_users_activation_expires_at",
                schema: "users",
                table: "users",
                column: "activation_expires_at",
                filter: "[account_status] = 'PendingActivation'");

            migrationBuilder.CreateIndex(
                name: "ux_users_normalized_email",
                schema: "users",
                table: "users",
                column: "normalized_email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_users_normalized_user_name",
                schema: "users",
                table: "users",
                column: "normalized_user_name",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_account_status",
                schema: "users",
                table: "users",
                sql: "[account_status] IN ('Active','PendingActivation','Deactivated')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_activation_expiry",
                schema: "users",
                table: "users",
                sql: "[account_status] <> 'PendingActivation' OR [activation_expires_at] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_first_name",
                schema: "users",
                table: "users",
                sql: "[first_name] COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^A-Za-zء-ي ]%'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_last_name",
                schema: "users",
                table: "users",
                sql: "[last_name] COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^A-Za-zء-ي ]%'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_user_type",
                schema: "users",
                table: "users",
                sql: "[user_type] IN ('External','Internal')");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                schema: "users",
                table: "roles",
                column: "normalized_name",
                unique: true,
                filter: "[normalized_name] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_user_logins_user_id",
                schema: "users",
                table: "user_logins",
                column: "user_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_external_user_profiles_avatars_avatar_id",
                schema: "users",
                table: "external_user_profiles",
                column: "avatar_id",
                principalSchema: "users",
                principalTable: "avatars",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_external_user_profiles_users_terms_accepted_by_user_id",
                schema: "users",
                table: "external_user_profiles",
                column: "terms_accepted_by_user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_external_user_profiles_users_user_id",
                schema: "users",
                table: "external_user_profiles",
                column: "user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_internal_users_avatars_avatar_id",
                schema: "users",
                table: "internal_users",
                column: "avatar_id",
                principalSchema: "users",
                principalTable: "avatars",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_internal_users_users_updated_by_user_id",
                schema: "users",
                table: "internal_users",
                column: "updated_by_user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_internal_users_users_user_id",
                schema: "users",
                table: "internal_users",
                column: "user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_login_audit_users_user_id",
                schema: "users",
                table: "login_audit",
                column: "user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_otp_challenges_users_initiated_by_user_id",
                schema: "users",
                table: "otp_challenges",
                column: "initiated_by_user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_otp_challenges_users_user_id",
                schema: "users",
                table: "otp_challenges",
                column: "user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_quick_login_registrations_users_user_id",
                schema: "users",
                table: "quick_login_registrations",
                column: "user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_role_claims_roles_role_id",
                schema: "users",
                table: "role_claims",
                column: "role_id",
                principalSchema: "users",
                principalTable: "roles",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_accessibility_needs_external_user_profiles_user_id",
                schema: "users",
                table: "user_accessibility_needs",
                column: "user_id",
                principalSchema: "users",
                principalTable: "external_user_profiles",
                principalColumn: "user_id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_claims_users_user_id",
                schema: "users",
                table: "user_claims",
                column: "user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_roles_roles_role_id",
                schema: "users",
                table: "user_roles",
                column: "role_id",
                principalSchema: "users",
                principalTable: "roles",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_roles_users_user_id",
                schema: "users",
                table: "user_roles",
                column: "user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_rule_assignments_users_assigned_by_user_id",
                schema: "users",
                table: "user_rule_assignments",
                column: "assigned_by_user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_rule_assignments_users_user_id",
                schema: "users",
                table: "user_rule_assignments",
                column: "user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_rule_history_users_changed_by_user_id",
                schema: "users",
                table: "user_rule_history",
                column: "changed_by_user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_rule_history_users_user_id",
                schema: "users",
                table: "user_rule_history",
                column: "user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_sessions_users_user_id",
                schema: "users",
                table: "user_sessions",
                column: "user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_settings_users_user_id",
                schema: "users",
                table: "user_settings",
                column: "user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_tokens_users_user_id",
                schema: "users",
                table: "user_tokens",
                column: "user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_users_users_created_by_user_id",
                schema: "users",
                table: "users",
                column: "created_by_user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_users_users_updated_by_user_id",
                schema: "users",
                table: "users",
                column: "updated_by_user_id",
                principalSchema: "users",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_external_user_profiles_avatars_avatar_id",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropForeignKey(
                name: "FK_external_user_profiles_users_terms_accepted_by_user_id",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropForeignKey(
                name: "FK_external_user_profiles_users_user_id",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropForeignKey(
                name: "FK_internal_users_avatars_avatar_id",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropForeignKey(
                name: "FK_internal_users_users_updated_by_user_id",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropForeignKey(
                name: "FK_internal_users_users_user_id",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropForeignKey(
                name: "FK_login_audit_users_user_id",
                schema: "users",
                table: "login_audit");

            migrationBuilder.DropForeignKey(
                name: "FK_otp_challenges_users_initiated_by_user_id",
                schema: "users",
                table: "otp_challenges");

            migrationBuilder.DropForeignKey(
                name: "FK_otp_challenges_users_user_id",
                schema: "users",
                table: "otp_challenges");

            migrationBuilder.DropForeignKey(
                name: "FK_quick_login_registrations_users_user_id",
                schema: "users",
                table: "quick_login_registrations");

            migrationBuilder.DropForeignKey(
                name: "FK_role_claims_roles_role_id",
                schema: "users",
                table: "role_claims");

            migrationBuilder.DropForeignKey(
                name: "FK_user_accessibility_needs_external_user_profiles_user_id",
                schema: "users",
                table: "user_accessibility_needs");

            migrationBuilder.DropForeignKey(
                name: "FK_user_claims_users_user_id",
                schema: "users",
                table: "user_claims");

            migrationBuilder.DropForeignKey(
                name: "FK_user_roles_roles_role_id",
                schema: "users",
                table: "user_roles");

            migrationBuilder.DropForeignKey(
                name: "FK_user_roles_users_user_id",
                schema: "users",
                table: "user_roles");

            migrationBuilder.DropForeignKey(
                name: "FK_user_rule_assignments_users_assigned_by_user_id",
                schema: "users",
                table: "user_rule_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_user_rule_assignments_users_user_id",
                schema: "users",
                table: "user_rule_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_user_rule_history_users_changed_by_user_id",
                schema: "users",
                table: "user_rule_history");

            migrationBuilder.DropForeignKey(
                name: "FK_user_rule_history_users_user_id",
                schema: "users",
                table: "user_rule_history");

            migrationBuilder.DropForeignKey(
                name: "FK_user_sessions_users_user_id",
                schema: "users",
                table: "user_sessions");

            migrationBuilder.DropForeignKey(
                name: "FK_user_settings_users_user_id",
                schema: "users",
                table: "user_settings");

            migrationBuilder.DropForeignKey(
                name: "FK_user_tokens_users_user_id",
                schema: "users",
                table: "user_tokens");

            migrationBuilder.DropForeignKey(
                name: "FK_users_users_created_by_user_id",
                schema: "users",
                table: "users");

            migrationBuilder.DropForeignKey(
                name: "FK_users_users_updated_by_user_id",
                schema: "users",
                table: "users");

            migrationBuilder.DropTable(
                name: "user_logins",
                schema: "users");

            migrationBuilder.DropPrimaryKey(
                name: "PK_verification_lockouts",
                schema: "users",
                table: "verification_lockouts");

            migrationBuilder.DropIndex(
                name: "ix_verification_lockouts_locked_until",
                schema: "users",
                table: "verification_lockouts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_verification_lockouts_scope",
                schema: "users",
                table: "verification_lockouts");

            migrationBuilder.DropIndex(
                name: "ix_user_sessions_expires_at",
                schema: "users",
                table: "user_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_sessions_revoked_reason",
                schema: "users",
                table: "user_sessions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_user_rule_assignments",
                schema: "users",
                table: "user_rule_assignments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_rules_age_range",
                schema: "users",
                table: "rules");

            migrationBuilder.DropCheckConstraint(
                name: "ck_rules_user_type",
                schema: "users",
                table: "rules");

            migrationBuilder.DropCheckConstraint(
                name: "ck_quick_login_revoked_reason",
                schema: "users",
                table: "quick_login_registrations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_quick_login_state",
                schema: "users",
                table: "quick_login_registrations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_otp_challenges_purpose",
                schema: "users",
                table: "otp_challenges");

            migrationBuilder.DropIndex(
                name: "ix_login_audit_occurred_at",
                schema: "users",
                table: "login_audit");

            migrationBuilder.DropCheckConstraint(
                name: "ck_login_audit_client_type",
                schema: "users",
                table: "login_audit");

            migrationBuilder.DropCheckConstraint(
                name: "ck_login_audit_outcome",
                schema: "users",
                table: "login_audit");

            migrationBuilder.DropIndex(
                name: "ix_internal_users_avatar_id",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropIndex(
                name: "ix_internal_users_updated_by_user_id",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropPrimaryKey(
                name: "PK_users",
                schema: "users",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ix_users_activation_expires_at",
                schema: "users",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ux_users_normalized_email",
                schema: "users",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ux_users_normalized_user_name",
                schema: "users",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_account_status",
                schema: "users",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_activation_expiry",
                schema: "users",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_first_name",
                schema: "users",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_last_name",
                schema: "users",
                table: "users");

            migrationBuilder.DropCheckConstraint(
                name: "ck_users_user_type",
                schema: "users",
                table: "users");

            migrationBuilder.DropPrimaryKey(
                name: "PK_user_tokens",
                schema: "users",
                table: "user_tokens");

            migrationBuilder.DropPrimaryKey(
                name: "PK_user_roles",
                schema: "users",
                table: "user_roles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_user_claims",
                schema: "users",
                table: "user_claims");

            migrationBuilder.DropPrimaryKey(
                name: "PK_roles",
                schema: "users",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "RoleNameIndex",
                schema: "users",
                table: "roles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_role_claims",
                schema: "users",
                table: "role_claims");

            migrationBuilder.DropPrimaryKey(
                name: "PK_external_user_profiles",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropIndex(
                name: "ix_external_user_profiles_terms_accepted_by",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropIndex(
                name: "ux_external_user_profiles_mobile_e164",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropCheckConstraint(
                name: "ck_external_user_profiles_gender",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropCheckConstraint(
                name: "ck_external_user_profiles_life_stage",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropCheckConstraint(
                name: "ck_external_user_profiles_mobile_digits",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropCheckConstraint(
                name: "ck_external_user_profiles_qr_code",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropColumn(
                name: "scope",
                schema: "users",
                table: "verification_lockouts");

            migrationBuilder.DropColumn(
                name: "updated_at",
                schema: "users",
                table: "verification_lockouts");

            migrationBuilder.DropColumn(
                name: "marketing_emails_opt_in",
                schema: "users",
                table: "user_settings");

            migrationBuilder.DropColumn(
                name: "newsletter_opt_in",
                schema: "users",
                table: "user_settings");

            migrationBuilder.DropColumn(
                name: "age_from",
                schema: "users",
                table: "rules");

            migrationBuilder.DropColumn(
                name: "age_to",
                schema: "users",
                table: "rules");

            migrationBuilder.DropColumn(
                name: "user_type",
                schema: "users",
                table: "rules");

            migrationBuilder.DropColumn(
                name: "client_type",
                schema: "users",
                table: "login_audit");

            migrationBuilder.DropColumn(
                name: "email_masked",
                schema: "users",
                table: "login_audit");

            migrationBuilder.DropColumn(
                name: "ip_address",
                schema: "users",
                table: "login_audit");

            migrationBuilder.DropColumn(
                name: "avatar_id",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropColumn(
                name: "mobile_phone",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropColumn(
                name: "updated_at",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropColumn(
                name: "updated_by_user_id",
                schema: "users",
                table: "internal_users");

            migrationBuilder.DropColumn(
                name: "activation_expires_at",
                schema: "users",
                table: "users");

            migrationBuilder.DropColumn(
                name: "created_at",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropColumn(
                name: "life_stage",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropColumn(
                name: "mobile_country_id",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropColumn(
                name: "mobile_e164",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropColumn(
                name: "mobile_national_number",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropColumn(
                name: "terms_accepted_by_user_id",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropColumn(
                name: "terms_version",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.DropColumn(
                name: "updated_at",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.RenameTable(
                name: "users",
                schema: "users",
                newName: "AspNetUsers",
                newSchema: "users");

            migrationBuilder.RenameTable(
                name: "user_tokens",
                schema: "users",
                newName: "AspNetUserTokens",
                newSchema: "users");

            migrationBuilder.RenameTable(
                name: "user_roles",
                schema: "users",
                newName: "AspNetUserRoles",
                newSchema: "users");

            migrationBuilder.RenameTable(
                name: "user_claims",
                schema: "users",
                newName: "AspNetUserClaims",
                newSchema: "users");

            migrationBuilder.RenameTable(
                name: "roles",
                schema: "users",
                newName: "AspNetRoles",
                newSchema: "users");

            migrationBuilder.RenameTable(
                name: "role_claims",
                schema: "users",
                newName: "AspNetRoleClaims",
                newSchema: "users");

            migrationBuilder.RenameTable(
                name: "external_user_profiles",
                schema: "users",
                newName: "external_users",
                newSchema: "users");

            migrationBuilder.RenameColumn(
                name: "changed_by_user_id",
                schema: "users",
                table: "user_rule_history",
                newName: "changed_by");

            migrationBuilder.RenameIndex(
                name: "IX_user_rule_history_changed_by_user_id",
                schema: "users",
                table: "user_rule_history",
                newName: "IX_user_rule_history_changed_by");

            migrationBuilder.RenameColumn(
                name: "assigned_by_user_id",
                schema: "users",
                table: "user_rule_assignments",
                newName: "assigned_by");

            migrationBuilder.RenameIndex(
                name: "ix_user_rule_assignments_assigned_by",
                schema: "users",
                table: "user_rule_assignments",
                newName: "IX_user_rule_assignments_assigned_by");

            migrationBuilder.RenameIndex(
                name: "ix_user_accessibility_needs_disability_type_id",
                schema: "users",
                table: "user_accessibility_needs",
                newName: "IX_user_accessibility_needs_disability_type_id");

            migrationBuilder.RenameColumn(
                name: "revoked_reason",
                schema: "users",
                table: "quick_login_registrations",
                newName: "disabled_reason");

            migrationBuilder.RenameColumn(
                name: "revoked_at",
                schema: "users",
                table: "quick_login_registrations",
                newName: "disabled_at");

            migrationBuilder.RenameIndex(
                name: "ix_quick_login_user_id",
                schema: "users",
                table: "quick_login_registrations",
                newName: "IX_quick_login_registrations_user_id");

            migrationBuilder.RenameIndex(
                name: "ix_otp_challenges_user_id",
                schema: "users",
                table: "otp_challenges",
                newName: "IX_otp_challenges_user_id");

            migrationBuilder.RenameIndex(
                name: "ix_otp_challenges_initiated_by_user_id",
                schema: "users",
                table: "otp_challenges",
                newName: "IX_otp_challenges_initiated_by_user_id");

            migrationBuilder.RenameColumn(
                name: "email",
                schema: "users",
                table: "AspNetUsers",
                newName: "Email");

            migrationBuilder.RenameColumn(
                name: "id",
                schema: "users",
                table: "AspNetUsers",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "user_type",
                schema: "users",
                table: "AspNetUsers",
                newName: "UserType");

            migrationBuilder.RenameColumn(
                name: "user_name",
                schema: "users",
                table: "AspNetUsers",
                newName: "UserName");

            migrationBuilder.RenameColumn(
                name: "updated_by_user_id",
                schema: "users",
                table: "AspNetUsers",
                newName: "UpdatedBy");

            migrationBuilder.RenameColumn(
                name: "updated_at",
                schema: "users",
                table: "AspNetUsers",
                newName: "UpdatedOn");

            migrationBuilder.RenameColumn(
                name: "two_factor_enabled",
                schema: "users",
                table: "AspNetUsers",
                newName: "TwoFactorEnabled");

            migrationBuilder.RenameColumn(
                name: "security_stamp",
                schema: "users",
                table: "AspNetUsers",
                newName: "SecurityStamp");

            migrationBuilder.RenameColumn(
                name: "row_version",
                schema: "users",
                table: "AspNetUsers",
                newName: "RowVersion");

            migrationBuilder.RenameColumn(
                name: "phone_number_confirmed",
                schema: "users",
                table: "AspNetUsers",
                newName: "PhoneNumberConfirmed");

            migrationBuilder.RenameColumn(
                name: "phone_number",
                schema: "users",
                table: "AspNetUsers",
                newName: "PhoneNumber");

            migrationBuilder.RenameColumn(
                name: "password_hash",
                schema: "users",
                table: "AspNetUsers",
                newName: "PasswordHash");

            migrationBuilder.RenameColumn(
                name: "normalized_user_name",
                schema: "users",
                table: "AspNetUsers",
                newName: "NormalizedUserName");

            migrationBuilder.RenameColumn(
                name: "normalized_email",
                schema: "users",
                table: "AspNetUsers",
                newName: "NormalizedEmail");

            migrationBuilder.RenameColumn(
                name: "lockout_end",
                schema: "users",
                table: "AspNetUsers",
                newName: "LockoutEnd");

            migrationBuilder.RenameColumn(
                name: "lockout_enabled",
                schema: "users",
                table: "AspNetUsers",
                newName: "LockoutEnabled");

            migrationBuilder.RenameColumn(
                name: "last_name",
                schema: "users",
                table: "AspNetUsers",
                newName: "LastName");

            migrationBuilder.RenameColumn(
                name: "is_active",
                schema: "users",
                table: "AspNetUsers",
                newName: "IsActive");

            migrationBuilder.RenameColumn(
                name: "first_name",
                schema: "users",
                table: "AspNetUsers",
                newName: "FirstName");

            migrationBuilder.RenameColumn(
                name: "email_confirmed",
                schema: "users",
                table: "AspNetUsers",
                newName: "EmailConfirmed");

            migrationBuilder.RenameColumn(
                name: "created_by_user_id",
                schema: "users",
                table: "AspNetUsers",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "created_at",
                schema: "users",
                table: "AspNetUsers",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "concurrency_stamp",
                schema: "users",
                table: "AspNetUsers",
                newName: "ConcurrencyStamp");

            migrationBuilder.RenameColumn(
                name: "account_status",
                schema: "users",
                table: "AspNetUsers",
                newName: "AccountStatus");

            migrationBuilder.RenameColumn(
                name: "access_failed_count",
                schema: "users",
                table: "AspNetUsers",
                newName: "AccessFailedCount");

            migrationBuilder.RenameColumn(
                name: "password_changed_at",
                schema: "users",
                table: "AspNetUsers",
                newName: "PendingActivationExpiresAt");

            migrationBuilder.RenameIndex(
                name: "IX_users_updated_by_user_id",
                schema: "users",
                table: "AspNetUsers",
                newName: "IX_AspNetUsers_UpdatedBy");

            migrationBuilder.RenameIndex(
                name: "IX_users_created_by_user_id",
                schema: "users",
                table: "AspNetUsers",
                newName: "IX_AspNetUsers_CreatedBy");

            migrationBuilder.RenameColumn(
                name: "value",
                schema: "users",
                table: "AspNetUserTokens",
                newName: "Value");

            migrationBuilder.RenameColumn(
                name: "name",
                schema: "users",
                table: "AspNetUserTokens",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "login_provider",
                schema: "users",
                table: "AspNetUserTokens",
                newName: "LoginProvider");

            migrationBuilder.RenameColumn(
                name: "user_id",
                schema: "users",
                table: "AspNetUserTokens",
                newName: "UserId");

            migrationBuilder.RenameColumn(
                name: "role_id",
                schema: "users",
                table: "AspNetUserRoles",
                newName: "RoleId");

            migrationBuilder.RenameColumn(
                name: "user_id",
                schema: "users",
                table: "AspNetUserRoles",
                newName: "UserId");

            migrationBuilder.RenameIndex(
                name: "IX_user_roles_role_id",
                schema: "users",
                table: "AspNetUserRoles",
                newName: "IX_AspNetUserRoles_RoleId");

            migrationBuilder.RenameColumn(
                name: "id",
                schema: "users",
                table: "AspNetUserClaims",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "user_id",
                schema: "users",
                table: "AspNetUserClaims",
                newName: "UserId");

            migrationBuilder.RenameColumn(
                name: "claim_value",
                schema: "users",
                table: "AspNetUserClaims",
                newName: "ClaimValue");

            migrationBuilder.RenameColumn(
                name: "claim_type",
                schema: "users",
                table: "AspNetUserClaims",
                newName: "ClaimType");

            migrationBuilder.RenameIndex(
                name: "IX_user_claims_user_id",
                schema: "users",
                table: "AspNetUserClaims",
                newName: "IX_AspNetUserClaims_UserId");

            migrationBuilder.RenameColumn(
                name: "name",
                schema: "users",
                table: "AspNetRoles",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "id",
                schema: "users",
                table: "AspNetRoles",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "normalized_name",
                schema: "users",
                table: "AspNetRoles",
                newName: "NormalizedName");

            migrationBuilder.RenameColumn(
                name: "concurrency_stamp",
                schema: "users",
                table: "AspNetRoles",
                newName: "ConcurrencyStamp");

            migrationBuilder.RenameColumn(
                name: "id",
                schema: "users",
                table: "AspNetRoleClaims",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "role_id",
                schema: "users",
                table: "AspNetRoleClaims",
                newName: "RoleId");

            migrationBuilder.RenameColumn(
                name: "claim_value",
                schema: "users",
                table: "AspNetRoleClaims",
                newName: "ClaimValue");

            migrationBuilder.RenameColumn(
                name: "claim_type",
                schema: "users",
                table: "AspNetRoleClaims",
                newName: "ClaimType");

            migrationBuilder.RenameIndex(
                name: "IX_role_claims_role_id",
                schema: "users",
                table: "AspNetRoleClaims",
                newName: "IX_AspNetRoleClaims_RoleId");

            migrationBuilder.RenameIndex(
                name: "ux_external_user_profiles_qr_code",
                schema: "users",
                table: "external_users",
                newName: "ux_external_users_qr_code");

            migrationBuilder.RenameIndex(
                name: "ix_external_user_profiles_avatar_id",
                schema: "users",
                table: "external_users",
                newName: "IX_external_users_avatar_id");

            migrationBuilder.AlterColumn<string>(
                name: "scope_key",
                schema: "users",
                table: "verification_lockouts",
                type: "varchar(100)",
                unicode: false,
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(64)",
                oldUnicode: false,
                oldMaxLength: 64);

            migrationBuilder.AddColumn<string>(
                name: "purpose",
                schema: "users",
                table: "verification_lockouts",
                type: "varchar(25)",
                unicode: false,
                maxLength: 25,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<DateTime>(
                name: "updated_at",
                schema: "users",
                table: "user_settings",
                type: "datetime2(3)",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)",
                oldDefaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                schema: "users",
                table: "user_settings",
                type: "datetime2(3)",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)",
                oldDefaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<Guid>(
                name: "created_by",
                schema: "users",
                table: "user_settings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "email_notifications_enabled",
                schema: "users",
                table: "user_settings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by",
                schema: "users",
                table: "user_settings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "last_used_at",
                schema: "users",
                table: "user_sessions",
                type: "datetime2(3)",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "expires_at",
                schema: "users",
                table: "user_sessions",
                type: "datetime2(3)",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                schema: "users",
                table: "user_accessibility_needs",
                type: "datetime2(3)",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)",
                oldDefaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AlterColumn<byte>(
                name: "sort_order",
                schema: "users",
                table: "rules",
                type: "tinyint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AddColumn<bool>(
                name: "is_age_based",
                schema: "users",
                table: "rules",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "is_staff",
                schema: "users",
                table: "rules",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "target_email",
                schema: "users",
                table: "otp_challenges",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(254)",
                oldMaxLength: 254);

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                schema: "users",
                table: "otp_challenges",
                type: "datetime2(3)",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)",
                oldDefaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AddColumn<string>(
                name: "channel",
                schema: "users",
                table: "otp_challenges",
                type: "varchar(5)",
                unicode: false,
                maxLength: 5,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "outcome",
                schema: "users",
                table: "login_audit",
                type: "varchar(25)",
                unicode: false,
                maxLength: 25,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(30)",
                oldUnicode: false,
                oldMaxLength: 30);

            migrationBuilder.AddColumn<byte[]>(
                name: "row_version",
                schema: "users",
                table: "internal_users",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<string>(
                name: "user_kind",
                schema: "users",
                table: "internal_users",
                type: "varchar(8)",
                unicode: false,
                maxLength: 8,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<byte>(
                name: "sort_order",
                schema: "users",
                table: "disability_types",
                type: "tinyint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<byte>(
                name: "sort_order",
                schema: "users",
                table: "avatars",
                type: "tinyint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "users",
                table: "AspNetUsers",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256);

            migrationBuilder.AlterColumn<string>(
                name: "UserType",
                schema: "users",
                table: "AspNetUsers",
                type: "varchar(5)",
                unicode: false,
                maxLength: 5,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(8)",
                oldUnicode: false,
                oldMaxLength: 8);

            migrationBuilder.AlterColumn<string>(
                name: "UserName",
                schema: "users",
                table: "AspNetUsers",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256);

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedOn",
                schema: "users",
                table: "AspNetUsers",
                type: "datetime2(3)",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)",
                oldDefaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AlterColumn<string>(
                name: "NormalizedUserName",
                schema: "users",
                table: "AspNetUsers",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256);

            migrationBuilder.AlterColumn<string>(
                name: "NormalizedEmail",
                schema: "users",
                table: "AspNetUsers",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "users",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldDefaultValue: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "users",
                table: "AspNetUsers",
                type: "datetime2(3)",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2(3)",
                oldDefaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.AlterColumn<string>(
                name: "AccountStatus",
                schema: "users",
                table: "AspNetUsers",
                type: "varchar(17)",
                unicode: false,
                maxLength: 17,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(17)",
                oldUnicode: false,
                oldMaxLength: 17,
                oldDefaultValueSql: "'Active'");

            migrationBuilder.AddColumn<string>(
                name: "MobileCountryCode",
                schema: "users",
                table: "AspNetUsers",
                type: "varchar(5)",
                unicode: false,
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MobileNationalNumber",
                schema: "users",
                table: "AspNetUsers",
                type: "varchar(15)",
                unicode: false,
                maxLength: 15,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserKind",
                schema: "users",
                table: "AspNetUsers",
                type: "varchar(8)",
                unicode: false,
                maxLength: 8,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "qr_code",
                schema: "users",
                table: "external_users",
                type: "char(10)",
                nullable: false,
                collation: "Latin1_General_BIN",
                oldClrType: typeof(string),
                oldType: "char(10)",
                oldCollation: "Latin1_General_100_BIN2");

            migrationBuilder.AddColumn<bool>(
                name: "notify_ilmi_special_needs",
                schema: "users",
                table: "external_users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "receive_newsletter",
                schema: "users",
                table: "external_users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "user_kind",
                schema: "users",
                table: "external_users",
                type: "varchar(8)",
                unicode: false,
                maxLength: 8,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MobileUniquenessKey",
                schema: "users",
                table: "AspNetUsers",
                type: "varchar(36)",
                unicode: false,
                maxLength: 36,
                nullable: true,
                computedColumnSql: "CASE WHEN [UserType] = 'Child' THEN CONVERT([varchar](36), [Id]) ELSE '' END",
                stored: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_verification_lockouts",
                schema: "users",
                table: "verification_lockouts",
                columns: new[] { "purpose", "scope_key" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_user_rule_assignments",
                schema: "users",
                table: "user_rule_assignments",
                columns: new[] { "user_id", "rule_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_AspNetUsers_Id_UserKind",
                schema: "users",
                table: "AspNetUsers",
                columns: new[] { "Id", "UserKind" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetUsers",
                schema: "users",
                table: "AspNetUsers",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetUserTokens",
                schema: "users",
                table: "AspNetUserTokens",
                columns: new[] { "UserId", "LoginProvider", "Name" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetUserRoles",
                schema: "users",
                table: "AspNetUserRoles",
                columns: new[] { "UserId", "RoleId" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetUserClaims",
                schema: "users",
                table: "AspNetUserClaims",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetRoles",
                schema: "users",
                table: "AspNetRoles",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AspNetRoleClaims",
                schema: "users",
                table: "AspNetRoleClaims",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_external_users",
                schema: "users",
                table: "external_users",
                column: "user_id");

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                schema: "users",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "users",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "disability_types",
                keyColumn: "id",
                keyValue: (short)1,
                columns: new[] { "code", "sort_order" },
                values: new object[] { "UNABLE_TO_WALK", (byte)1 });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "disability_types",
                keyColumn: "id",
                keyValue: (short)2,
                columns: new[] { "code", "sort_order" },
                values: new object[] { "UNABLE_TO_WALK_LONG_DISTANCES", (byte)2 });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "disability_types",
                keyColumn: "id",
                keyValue: (short)3,
                columns: new[] { "code", "sort_order" },
                values: new object[] { "VISUAL_IMPAIRMENT_BLINDNESS", (byte)3 });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "disability_types",
                keyColumn: "id",
                keyValue: (short)4,
                columns: new[] { "code", "sort_order" },
                values: new object[] { "HEARING_LOSS_DEAFNESS", (byte)4 });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "rules",
                keyColumn: "id",
                keyValue: (short)1,
                columns: new[] { "code", "is_age_based", "is_staff", "sort_order" },
                values: new object[] { "CHILD", true, false, (byte)1 });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "rules",
                keyColumn: "id",
                keyValue: (short)2,
                columns: new[] { "code", "is_age_based", "is_staff", "sort_order" },
                values: new object[] { "TEEN", true, false, (byte)2 });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "rules",
                keyColumn: "id",
                keyValue: (short)3,
                columns: new[] { "code", "is_age_based", "is_staff", "sort_order" },
                values: new object[] { "ADULT", true, false, (byte)3 });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "rules",
                keyColumn: "id",
                keyValue: (short)4,
                columns: new[] { "code", "is_age_based", "is_staff", "sort_order" },
                values: new object[] { "PARENT", false, false, (byte)4 });

            migrationBuilder.UpdateData(
                schema: "users",
                table: "rules",
                keyColumn: "id",
                keyValue: (short)5,
                columns: new[] { "code", "is_age_based", "is_staff", "sort_order" },
                values: new object[] { "REGISTRATION_OFFICER", false, true, (byte)5 });

            migrationBuilder.AddCheckConstraint(
                name: "ck_verification_lockouts_purpose",
                schema: "users",
                table: "verification_lockouts",
                sql: "[purpose] IN ('Registration','Login','PasswordReset','DependentVerification','EmailChange')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_sessions_revoked_reason",
                schema: "users",
                table: "user_sessions",
                sql: "[revoked_reason] IS NULL OR [revoked_reason] IN ('UserLogout','SystemRevoked')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_quick_login_disabled_reason",
                schema: "users",
                table: "quick_login_registrations",
                sql: "[disabled_reason] IS NULL OR [disabled_reason] IN ('UserDisabled','PasswordChanged','OtherUserEnabled','OtherUserLoggedIn','AccountDeactivated')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_quick_login_state",
                schema: "users",
                table: "quick_login_registrations",
                sql: "([is_enabled] = 1 AND [disabled_at] IS NULL) OR ([is_enabled] = 0 AND [disabled_at] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_otp_challenges_channel",
                schema: "users",
                table: "otp_challenges",
                sql: "[channel] IN ('Email')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_otp_challenges_purpose",
                schema: "users",
                table: "otp_challenges",
                sql: "[purpose] IN ('Registration','Login','PasswordReset','DependentVerification','EmailChange')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_login_audit_outcome",
                schema: "users",
                table: "login_audit",
                sql: "[outcome] IN ('Success','InvalidCredentials','InvalidOtp','AccountLocked','AccountInactive')");

            migrationBuilder.CreateIndex(
                name: "IX_internal_users_user_id_user_kind",
                schema: "users",
                table: "internal_users",
                columns: new[] { "user_id", "user_kind" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_internal_users_user_kind",
                schema: "users",
                table: "internal_users",
                sql: "[user_kind] = 'Internal'");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                schema: "users",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_users_mobile",
                schema: "users",
                table: "AspNetUsers",
                columns: new[] { "MobileCountryCode", "MobileNationalNumber", "MobileUniquenessKey" },
                unique: true,
                filter: "[MobileNationalNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_users_normalized_email",
                schema: "users",
                table: "AspNetUsers",
                column: "NormalizedEmail",
                unique: true,
                filter: "[NormalizedEmail] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_account_status",
                schema: "users",
                table: "AspNetUsers",
                sql: "[AccountStatus] IN ('Active','PendingActivation','Deactivated')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_kind_profile",
                schema: "users",
                table: "AspNetUsers",
                sql: "([UserKind] = 'External' AND [UserType] IS NOT NULL AND [MobileCountryCode] IS NOT NULL AND [MobileNationalNumber] IS NOT NULL) OR ([UserKind] = 'Internal' AND [UserType] IS NULL AND (([MobileCountryCode] IS NULL AND [MobileNationalNumber] IS NULL) OR ([MobileCountryCode] IS NOT NULL AND [MobileNationalNumber] IS NOT NULL)))");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_pending_activation_expiry",
                schema: "users",
                table: "AspNetUsers",
                sql: "[AccountStatus] <> 'PendingActivation' OR [PendingActivationExpiresAt] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_user_kind",
                schema: "users",
                table: "AspNetUsers",
                sql: "[UserKind] IN ('External','Internal')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_user_type",
                schema: "users",
                table: "AspNetUsers",
                sql: "[UserType] IS NULL OR [UserType] IN ('Child','Teen','Adult')");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                schema: "users",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_external_users_user_id_user_kind",
                schema: "users",
                table: "external_users",
                columns: new[] { "user_id", "user_kind" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_external_users_gender",
                schema: "users",
                table: "external_users",
                sql: "[gender] IS NULL OR [gender] IN ('Male','Female')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_external_users_qr_code",
                schema: "users",
                table: "external_users",
                sql: "LEN([qr_code]) = 10 AND [qr_code] NOT LIKE '%[^0-9A-Z]%' COLLATE Latin1_General_BIN");

            migrationBuilder.AddCheckConstraint(
                name: "ck_external_users_user_kind",
                schema: "users",
                table: "external_users",
                sql: "[user_kind] = 'External'");

            migrationBuilder.CreateIndex(
                name: "ux_AspNetUserLogins_user_provider",
                schema: "users",
                table: "AspNetUserLogins",
                columns: new[] { "UserId", "LoginProvider" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                schema: "users",
                table: "AspNetRoleClaims",
                column: "RoleId",
                principalSchema: "users",
                principalTable: "AspNetRoles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                schema: "users",
                table: "AspNetUserClaims",
                column: "UserId",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                schema: "users",
                table: "AspNetUserRoles",
                column: "RoleId",
                principalSchema: "users",
                principalTable: "AspNetRoles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                schema: "users",
                table: "AspNetUserRoles",
                column: "UserId",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_AspNetUsers_CreatedBy",
                schema: "users",
                table: "AspNetUsers",
                column: "CreatedBy",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_AspNetUsers_UpdatedBy",
                schema: "users",
                table: "AspNetUsers",
                column: "UpdatedBy",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                schema: "users",
                table: "AspNetUserTokens",
                column: "UserId",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_external_users_AspNetUsers_user_id_user_kind",
                schema: "users",
                table: "external_users",
                columns: new[] { "user_id", "user_kind" },
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumns: new[] { "Id", "UserKind" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_external_users_avatars_avatar_id",
                schema: "users",
                table: "external_users",
                column: "avatar_id",
                principalSchema: "users",
                principalTable: "avatars",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_internal_users_AspNetUsers_user_id_user_kind",
                schema: "users",
                table: "internal_users",
                columns: new[] { "user_id", "user_kind" },
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumns: new[] { "Id", "UserKind" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_login_audit_AspNetUsers_user_id",
                schema: "users",
                table: "login_audit",
                column: "user_id",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_otp_challenges_AspNetUsers_initiated_by_user_id",
                schema: "users",
                table: "otp_challenges",
                column: "initiated_by_user_id",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_otp_challenges_AspNetUsers_user_id",
                schema: "users",
                table: "otp_challenges",
                column: "user_id",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_quick_login_registrations_AspNetUsers_user_id",
                schema: "users",
                table: "quick_login_registrations",
                column: "user_id",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_accessibility_needs_AspNetUsers_user_id",
                schema: "users",
                table: "user_accessibility_needs",
                column: "user_id",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_rule_assignments_AspNetUsers_assigned_by",
                schema: "users",
                table: "user_rule_assignments",
                column: "assigned_by",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_rule_assignments_AspNetUsers_user_id",
                schema: "users",
                table: "user_rule_assignments",
                column: "user_id",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_rule_history_AspNetUsers_changed_by",
                schema: "users",
                table: "user_rule_history",
                column: "changed_by",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_rule_history_AspNetUsers_user_id",
                schema: "users",
                table: "user_rule_history",
                column: "user_id",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_sessions_AspNetUsers_user_id",
                schema: "users",
                table: "user_sessions",
                column: "user_id",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_settings_AspNetUsers_user_id",
                schema: "users",
                table: "user_settings",
                column: "user_id",
                principalSchema: "users",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
