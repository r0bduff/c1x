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

            // DF-010 Req 9: of each person's builds of one plan, the last one worked on stays and takes the others' links.
            migrationBuilder.Sql("""
                UPDATE builds b SET hidden = true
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

            migrationBuilder.CreateIndex(
                name: "ix_builds_person_plan_query_hash",
                table: "builds",
                columns: new[] { "person_id", "plan_id", "query_hash" },
                unique: true);
        }
    }
}
