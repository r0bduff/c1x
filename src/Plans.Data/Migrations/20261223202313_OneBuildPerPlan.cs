using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class OneBuildPerPlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_builds_person_plan_query_hash",
                table: "builds");

            migrationBuilder.AddColumn<bool>(
                name: "hidden",
                table: "builds",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "revision",
                table: "builds",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // DF-010 Req 9: of each person's builds of one plan, the last one worked on stays and takes the others' links.
            // A hidden build gives up its size's hash, so the index `Down` puts back never meets two builds at one size.
            migrationBuilder.Sql("""
                UPDATE builds b SET hidden = true, query_hash = sha256(convert_to('hidden:' || b.id, 'UTF8'))
                WHERE EXISTS (SELECT 1 FROM builds k WHERE k.person_id = b.person_id AND k.plan_id = b.plan_id
                    AND (k.updated_at, k.id) > (b.updated_at, b.id));

                UPDATE links l SET build_id = k.id
                FROM builds b JOIN builds k ON k.person_id = b.person_id AND k.plan_id = b.plan_id AND NOT k.hidden
                WHERE l.build_id = b.id AND b.hidden;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_builds_person_plan",
                table: "builds",
                columns: new[] { "person_id", "plan_id" },
                unique: true,
                filter: "NOT hidden");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_builds_person_plan",
                table: "builds");

            migrationBuilder.DropColumn(
                name: "hidden",
                table: "builds");

            migrationBuilder.DropColumn(
                name: "revision",
                table: "builds");

            migrationBuilder.CreateIndex(
                name: "ix_builds_person_plan_query_hash",
                table: "builds",
                columns: new[] { "person_id", "plan_id", "query_hash" },
                unique: true);
        }
    }
}
