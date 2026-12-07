using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialReferenceData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "lumber_stock",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    display_name = table.Column<string>(type: "text", nullable: false),
                    actual_thickness = table.Column<decimal>(type: "numeric(8,4)", nullable: false),
                    actual_width = table.Column<decimal>(type: "numeric(8,4)", nullable: false),
                    treated = table.Column<bool>(type: "boolean", nullable: false),
                    retired = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lumber_stock", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tote_models",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    brand = table.Column<string>(type: "text", nullable: false),
                    model = table.Column<string>(type: "text", nullable: false),
                    store = table.Column<string>(type: "text", nullable: false),
                    nominal_gallons = table.Column<decimal>(type: "numeric(6,2)", nullable: false),
                    rim_width = table.Column<decimal>(type: "numeric(8,4)", nullable: false),
                    depth = table.Column<decimal>(type: "numeric(8,4)", nullable: false),
                    height_with_lid = table.Column<decimal>(type: "numeric(8,4)", nullable: false),
                    lip_height = table.Column<decimal>(type: "numeric(8,4)", nullable: false),
                    rim_thickness = table.Column<decimal>(type: "numeric(8,4)", nullable: false),
                    verified = table.Column<bool>(type: "boolean", nullable: false),
                    verified_by = table.Column<string>(type: "text", nullable: true),
                    verified_on = table.Column<DateOnly>(type: "date", nullable: true),
                    source_note = table.Column<string>(type: "text", nullable: true),
                    retired = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tote_models", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "lumber_stock_lengths",
                columns: table => new
                {
                    stock_id = table.Column<string>(type: "text", nullable: false),
                    length = table.Column<decimal>(type: "numeric(8,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lumber_stock_lengths", x => new { x.stock_id, x.length });
                    table.ForeignKey(
                        name: "fk_lumber_stock_lengths_lumber_stock_stock_id",
                        column: x => x.stock_id,
                        principalTable: "lumber_stock",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "lumber_stock",
                columns: new[] { "id", "actual_thickness", "actual_width", "created_at", "display_name", "treated" },
                values: new object[,]
                {
                    { "2x4", 1.5m, 3.5m, new DateTimeOffset(new DateTime(2026, 12, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "2x4 (kiln-dried stud)", false },
                    { "2x4-treated", 1.5m, 3.5m, new DateTimeOffset(new DateTime(2026, 12, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "2x4 pressure-treated", true }
                });

            migrationBuilder.InsertData(
                table: "tote_models",
                columns: new[] { "id", "brand", "created_at", "depth", "height_with_lid", "lip_height", "model", "nominal_gallons", "rim_thickness", "rim_width", "source_note", "store", "verified", "verified_by", "verified_on" },
                values: new object[] { "greenmade-27", "Greenmade", new DateTimeOffset(new DateTime(2026, 12, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 30m, 14.5m, 12.875m, "27 gal", 27m, 1.25m, 20.25m, "Measured from Robert's basement tote wall build.", "Costco", true, "Robert (own build)", new DateOnly(2026, 11, 18) });

            migrationBuilder.InsertData(
                table: "lumber_stock_lengths",
                columns: new[] { "length", "stock_id" },
                values: new object[,]
                {
                    { 96m, "2x4" },
                    { 120m, "2x4" },
                    { 144m, "2x4" },
                    { 192m, "2x4" },
                    { 96m, "2x4-treated" },
                    { 120m, "2x4-treated" },
                    { 144m, "2x4-treated" },
                    { 192m, "2x4-treated" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "lumber_stock_lengths");

            migrationBuilder.DropTable(
                name: "tote_models");

            migrationBuilder.DropTable(
                name: "lumber_stock");
        }
    }
}
