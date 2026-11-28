using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ilmi.Modules.Cms.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "cms");

            migrationBuilder.CreateTable(
                name: "content_pages",
                schema: "cms",
                columns: table => new
                {
                    page_key = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    locale = table.Column<string>(type: "char(2)", nullable: false),
                    payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    source_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    is_published = table.Column<bool>(type: "bit", nullable: false),
                    source_updated_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    fetched_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_content_pages", x => new { x.page_key, x.locale });
                    table.CheckConstraint("ck_content_pages_locale", "[locale] IN ('ar','en')");
                    table.CheckConstraint("ck_content_pages_payload_json", "ISJSON([payload]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "events",
                schema: "cms",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    source_system = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    source_id = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    starts_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    ends_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    image_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    raw_payload = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    source_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    is_published = table.Column<bool>(type: "bit", nullable: false),
                    source_updated_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    fetched_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_events", x => x.id);
                    table.CheckConstraint("ck_events_raw_payload_json", "[raw_payload] IS NULL OR ISJSON([raw_payload]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "exhibition_nodes",
                schema: "cms",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    parent_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    node_type = table.Column<string>(type: "varchar(8)", unicode: false, maxLength: 8, nullable: false),
                    sort_order = table.Column<short>(type: "smallint", nullable: false),
                    source_id = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    source_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    is_published = table.Column<bool>(type: "bit", nullable: false),
                    source_updated_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    fetched_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exhibition_nodes", x => x.id);
                    table.CheckConstraint("ck_exhibition_nodes_node_type", "[node_type] IN ('Wing','Gallery','Cluster')");
                    table.ForeignKey(
                        name: "FK_exhibition_nodes_exhibition_nodes_parent_id",
                        column: x => x.parent_id,
                        principalSchema: "cms",
                        principalTable: "exhibition_nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "onboarding_completions",
                schema: "cms",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    device_id = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    platform = table.Column<string>(type: "varchar(7)", unicode: false, maxLength: 7, nullable: true),
                    completed_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_onboarding_completions", x => x.id);
                    table.CheckConstraint("ck_onboarding_completions_platform", "[platform] IS NULL OR [platform] IN ('iOS','Android')");
                });

            migrationBuilder.CreateTable(
                name: "update_categories",
                schema: "cms",
                columns: table => new
                {
                    id = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name_en = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    name_ar = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    source_id = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    source_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    is_published = table.Column<bool>(type: "bit", nullable: false),
                    source_updated_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    fetched_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_update_categories", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "event_translations",
                schema: "cms",
                columns: table => new
                {
                    event_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    locale = table.Column<string>(type: "char(2)", nullable: false),
                    title = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_event_translations", x => new { x.event_id, x.locale });
                    table.CheckConstraint("ck_event_translations_locale", "[locale] IN ('ar','en')");
                    table.ForeignKey(
                        name: "FK_event_translations_events_event_id",
                        column: x => x.event_id,
                        principalSchema: "cms",
                        principalTable: "events",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "exhibition_node_translations",
                schema: "cms",
                columns: table => new
                {
                    node_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    locale = table.Column<string>(type: "char(2)", nullable: false),
                    name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exhibition_node_translations", x => new { x.node_id, x.locale });
                    table.CheckConstraint("ck_exhibition_node_translations_locale", "[locale] IN ('ar','en')");
                    table.ForeignKey(
                        name: "FK_exhibition_node_translations_exhibition_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "cms",
                        principalTable: "exhibition_nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "exhibitions",
                schema: "cms",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    node_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    category = table.Column<string>(type: "varchar(7)", unicode: false, maxLength: 7, nullable: true),
                    image_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    video_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    availability_from = table.Column<DateOnly>(type: "date", nullable: true),
                    availability_to = table.Column<DateOnly>(type: "date", nullable: true),
                    is_trending = table.Column<bool>(type: "bit", nullable: false),
                    trending_order = table.Column<int>(type: "int", nullable: true),
                    target_age_min = table.Column<byte>(type: "tinyint", nullable: true),
                    target_age_max = table.Column<byte>(type: "tinyint", nullable: true),
                    sort_order = table.Column<short>(type: "smallint", nullable: false),
                    source_id = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    source_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    is_published = table.Column<bool>(type: "bit", nullable: false),
                    source_updated_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    fetched_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exhibitions", x => x.id);
                    table.ForeignKey(
                        name: "FK_exhibitions_exhibition_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "cms",
                        principalTable: "exhibition_nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "updates",
                schema: "cms",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    update_type = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    category_id = table.Column<short>(type: "smallint", nullable: false),
                    image_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    published_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    source_id = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    source_hash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    is_published = table.Column<bool>(type: "bit", nullable: false),
                    source_updated_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    fetched_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_updates", x => x.id);
                    table.CheckConstraint("ck_updates_update_type", "[update_type] IN ('News','Announcement')");
                    table.ForeignKey(
                        name: "FK_updates_update_categories_category_id",
                        column: x => x.category_id,
                        principalSchema: "cms",
                        principalTable: "update_categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "exhibition_translations",
                schema: "cms",
                columns: table => new
                {
                    exhibition_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    locale = table.Column<string>(type: "char(2)", nullable: false),
                    name = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    location = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    price = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    target_audience = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    duration = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    disclaimer = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exhibition_translations", x => new { x.exhibition_id, x.locale });
                    table.CheckConstraint("ck_exhibition_translations_locale", "[locale] IN ('ar','en')");
                    table.ForeignKey(
                        name: "FK_exhibition_translations_exhibitions_exhibition_id",
                        column: x => x.exhibition_id,
                        principalSchema: "cms",
                        principalTable: "exhibitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "update_translations",
                schema: "cms",
                columns: table => new
                {
                    update_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    locale = table.Column<string>(type: "char(2)", nullable: false),
                    title = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    brief = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    body = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_update_translations", x => new { x.update_id, x.locale });
                    table.CheckConstraint("ck_update_translations_locale", "[locale] IN ('ar','en')");
                    table.ForeignKey(
                        name: "FK_update_translations_updates_update_id",
                        column: x => x.update_id,
                        principalSchema: "cms",
                        principalTable: "updates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_events_published_starts_at",
                schema: "cms",
                table: "events",
                columns: new[] { "is_published", "starts_at" });

            migrationBuilder.CreateIndex(
                name: "ux_events_source_system_source_id",
                schema: "cms",
                table: "events",
                columns: new[] { "source_system", "source_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_exhibition_nodes_parent_id",
                schema: "cms",
                table: "exhibition_nodes",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ux_exhibition_nodes_source_id",
                schema: "cms",
                table: "exhibition_nodes",
                column: "source_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_exhibitions_node_id",
                schema: "cms",
                table: "exhibitions",
                column: "node_id");

            migrationBuilder.CreateIndex(
                name: "ix_exhibitions_published_node",
                schema: "cms",
                table: "exhibitions",
                columns: new[] { "is_published", "node_id" });

            migrationBuilder.CreateIndex(
                name: "ix_exhibitions_trending_order",
                schema: "cms",
                table: "exhibitions",
                column: "trending_order",
                filter: "[is_trending] = 1");

            migrationBuilder.CreateIndex(
                name: "ux_exhibitions_source_id",
                schema: "cms",
                table: "exhibitions",
                column: "source_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_onboarding_completions_device_id",
                schema: "cms",
                table: "onboarding_completions",
                column: "device_id");

            migrationBuilder.CreateIndex(
                name: "ix_onboarding_completions_user_id",
                schema: "cms",
                table: "onboarding_completions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_update_categories_source_id",
                schema: "cms",
                table: "update_categories",
                column: "source_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_updates_category_id",
                schema: "cms",
                table: "updates",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_updates_published_published_at",
                schema: "cms",
                table: "updates",
                columns: new[] { "is_published", "published_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ux_updates_source_id",
                schema: "cms",
                table: "updates",
                column: "source_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "content_pages",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "event_translations",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "exhibition_node_translations",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "exhibition_translations",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "onboarding_completions",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "update_translations",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "events",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "exhibitions",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "updates",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "exhibition_nodes",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "update_categories",
                schema: "cms");
        }
    }
}
