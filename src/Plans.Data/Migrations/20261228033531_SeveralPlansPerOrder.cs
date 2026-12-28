using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeveralPlansPerOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_purchases_order_number",
                table: "purchases");

            migrationBuilder.DropIndex(
                name: "ix_purchases_stripe_session_id",
                table: "purchases");

            migrationBuilder.CreateIndex(
                name: "ix_purchases_order_plan",
                table: "purchases",
                columns: new[] { "order_number", "plan_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_purchases_session_plan",
                table: "purchases",
                columns: new[] { "stripe_session_id", "plan_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_purchases_order_plan",
                table: "purchases");

            migrationBuilder.DropIndex(
                name: "ix_purchases_session_plan",
                table: "purchases");

            migrationBuilder.CreateIndex(
                name: "ix_purchases_order_number",
                table: "purchases",
                column: "order_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_purchases_stripe_session_id",
                table: "purchases",
                column: "stripe_session_id",
                unique: true);
        }
    }
}
