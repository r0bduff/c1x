using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class UnlockLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "build_id",
                table: "links",
                type: "character varying(8)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset[]>(
                name: "wrong_attempt_times",
                table: "links",
                type: "timestamp with time zone[]",
                nullable: false,
                defaultValueSql: "'{}'::timestamptz[]");

            migrationBuilder.CreateTable(
                name: "builds",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    person_id = table.Column<long>(type: "bigint", nullable: false),
                    device_id = table.Column<long>(type: "bigint", nullable: true),
                    plan_id = table.Column<string>(type: "text", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    query = table.Column<string>(type: "text", nullable: false),
                    query_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                    progress = table.Column<string>(type: "jsonb", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_builds", x => x.id);
                    table.ForeignKey(
                        name: "fk_builds_devices",
                        column: x => x.device_id,
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_builds_people",
                        column: x => x.person_id,
                        principalTable: "people",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_links_build_id",
                table: "links",
                column: "build_id");

            migrationBuilder.CreateIndex(
                name: "ix_builds_device_id",
                table: "builds",
                column: "device_id");

            migrationBuilder.CreateIndex(
                name: "ix_builds_person_plan_query_hash",
                table: "builds",
                columns: new[] { "person_id", "plan_id", "query_hash" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_links_builds",
                table: "links",
                column: "build_id",
                principalTable: "builds",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_links_builds",
                table: "links");

            migrationBuilder.DropTable(
                name: "builds");

            migrationBuilder.DropIndex(
                name: "ix_links_build_id",
                table: "links");

            migrationBuilder.DropColumn(
                name: "build_id",
                table: "links");

            migrationBuilder.DropColumn(
                name: "wrong_attempt_times",
                table: "links");
        }
    }
}
