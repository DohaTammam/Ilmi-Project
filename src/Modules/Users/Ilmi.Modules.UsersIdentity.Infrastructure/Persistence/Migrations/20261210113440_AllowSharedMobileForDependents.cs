using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ilmi.Modules.UsersIdentity.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowSharedMobileForDependents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_external_user_profiles_mobile_e164",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.CreateIndex(
                name: "ix_external_user_profiles_mobile_e164",
                schema: "users",
                table: "external_user_profiles",
                column: "mobile_e164");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_external_user_profiles_mobile_e164",
                schema: "users",
                table: "external_user_profiles");

            migrationBuilder.CreateIndex(
                name: "ux_external_user_profiles_mobile_e164",
                schema: "users",
                table: "external_user_profiles",
                column: "mobile_e164",
                unique: true);
        }
    }
}
