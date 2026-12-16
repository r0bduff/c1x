using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class SheetStock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "actual_thickness",
                table: "lumber_stock",
                type: "numeric(9,5)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(8,4)");

            migrationBuilder.AddColumn<string>(
                name: "kind",
                table: "lumber_stock",
                type: "text",
                nullable: false,
                defaultValue: "board");

            migrationBuilder.InsertData(
                table: "lumber_stock",
                columns: new[] { "id", "actual_thickness", "actual_width", "created_at", "display_name", "kind", "treated" },
                values: new object[,]
                {
                    { "hardboard-1-4", 0.25m, 48m, new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "1/4 hardboard", "sheet", false },
                    { "pegboard-1-4", 0.25m, 48m, new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "1/4 pegboard", "sheet", false },
                    { "plywood-1-2", 0.46875m, 48m, new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "1/2 plywood", "sheet", false },
                    { "plywood-1-4", 0.21875m, 48m, new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "1/4 plywood", "sheet", false },
                    { "plywood-3-4", 0.71875m, 48m, new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "3/4 plywood", "sheet", false }
                });

            migrationBuilder.InsertData(
                table: "lumber_stock_lengths",
                columns: new[] { "length", "stock_id" },
                values: new object[,]
                {
                    { 96m, "hardboard-1-4" },
                    { 96m, "pegboard-1-4" },
                    { 96m, "plywood-1-2" },
                    { 96m, "plywood-1-4" },
                    { 96m, "plywood-3-4" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "hardboard-1-4" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "pegboard-1-4" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "plywood-1-2" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "plywood-1-4" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "plywood-3-4" });

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "hardboard-1-4");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "pegboard-1-4");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "plywood-1-2");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "plywood-1-4");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "plywood-3-4");

            migrationBuilder.DropColumn(
                name: "kind",
                table: "lumber_stock");

            migrationBuilder.AlterColumn<decimal>(
                name: "actual_thickness",
                table: "lumber_stock",
                type: "numeric(8,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(9,5)");
        }
    }
}
