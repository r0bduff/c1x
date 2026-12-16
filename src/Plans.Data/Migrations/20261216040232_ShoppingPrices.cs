using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class ShoppingPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "price_cents",
                table: "tote_models",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "price_checked_on",
                table: "tote_models",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "product_url",
                table: "tote_models",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "home_depot_url",
                table: "lumber_stock_lengths",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lowes_url",
                table: "lumber_stock_lengths",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "price_cents",
                table: "lumber_stock_lengths",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "price_checked_on",
                table: "lumber_stock_lengths",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "shop_name",
                table: "lumber_stock_lengths",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "hardware_products",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    box_size = table.Column<int>(type: "integer", nullable: true),
                    price_cents = table.Column<int>(type: "integer", nullable: false),
                    home_depot_url = table.Column<string>(type: "text", nullable: false),
                    lowes_url = table.Column<string>(type: "text", nullable: false),
                    price_checked_on = table.Column<DateOnly>(type: "date", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hardware_products", x => x.id);
                });

            migrationBuilder.InsertData(
                table: "hardware_products",
                columns: new[] { "id", "box_size", "created_at", "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[,]
                {
                    { "screw-2-5in", 100, new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/2%201%2F2%20in%20construction%20screws", "https://www.lowes.com/search?searchTerm=2%201%2F2%20in%20construction%20screws", 998, new DateOnly(2026, 12, 15) },
                    { "screw-3in", 100, new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/3%20in%20construction%20screws", "https://www.lowes.com/search?searchTerm=3%20in%20construction%20screws", 1198, new DateOnly(2026, 12, 15) },
                    { "wall-screw", 25, new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/1%2F4%20x%203%201%2F2%20in%20structural%20screws", "https://www.lowes.com/search?searchTerm=1%2F4%20x%203%201%2F2%20in%20structural%20screws", 2498, new DateOnly(2026, 12, 15) }
                });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "2x4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/2x4%208%20ft", "https://www.lowes.com/search?searchTerm=2x4%208%20ft", 428, new DateOnly(2026, 12, 15), "2x4 8 ft" });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 120m, "2x4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/2x4%2010%20ft", "https://www.lowes.com/search?searchTerm=2x4%2010%20ft", 698, new DateOnly(2026, 12, 15), "2x4 10 ft" });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 144m, "2x4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/2x4%2012%20ft", "https://www.lowes.com/search?searchTerm=2x4%2012%20ft", 898, new DateOnly(2026, 12, 15), "2x4 12 ft" });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 192m, "2x4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/2x4%2016%20ft", "https://www.lowes.com/search?searchTerm=2x4%2016%20ft", 1448, new DateOnly(2026, 12, 15), "2x4 16 ft" });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "2x4-treated" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/2x4%20pressure-treated%208%20ft", "https://www.lowes.com/search?searchTerm=2x4%20pressure-treated%208%20ft", 698, new DateOnly(2026, 12, 15), "2x4 pressure-treated 8 ft" });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 120m, "2x4-treated" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/2x4%20pressure-treated%2010%20ft", "https://www.lowes.com/search?searchTerm=2x4%20pressure-treated%2010%20ft", 1098, new DateOnly(2026, 12, 15), "2x4 pressure-treated 10 ft" });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 144m, "2x4-treated" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/2x4%20pressure-treated%2012%20ft", "https://www.lowes.com/search?searchTerm=2x4%20pressure-treated%2012%20ft", 1398, new DateOnly(2026, 12, 15), "2x4 pressure-treated 12 ft" });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 192m, "2x4-treated" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/2x4%20pressure-treated%2016%20ft", "https://www.lowes.com/search?searchTerm=2x4%20pressure-treated%2016%20ft", 2098, new DateOnly(2026, 12, 15), "2x4 pressure-treated 16 ft" });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "hardboard-1-4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/1%2F4%20hardboard%204x8%20ft%20sheet", "https://www.lowes.com/search?searchTerm=1%2F4%20hardboard%204x8%20ft%20sheet", 1898, new DateOnly(2026, 12, 15), "1/4 hardboard 4x8 ft sheet" });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "pegboard-1-4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/1%2F4%20pegboard%204x8%20ft%20sheet", "https://www.lowes.com/search?searchTerm=1%2F4%20pegboard%204x8%20ft%20sheet", 2298, new DateOnly(2026, 12, 15), "1/4 pegboard 4x8 ft sheet" });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "plywood-1-2" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/1%2F2%20plywood%204x8%20ft%20sheet", "https://www.lowes.com/search?searchTerm=1%2F2%20plywood%204x8%20ft%20sheet", 3998, new DateOnly(2026, 12, 15), "1/2 plywood 4x8 ft sheet" });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "plywood-1-4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/1%2F4%20plywood%204x8%20ft%20sheet", "https://www.lowes.com/search?searchTerm=1%2F4%20plywood%204x8%20ft%20sheet", 2598, new DateOnly(2026, 12, 15), "1/4 plywood 4x8 ft sheet" });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "plywood-3-4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { "https://www.homedepot.com/s/3%2F4%20plywood%204x8%20ft%20sheet", "https://www.lowes.com/search?searchTerm=3%2F4%20plywood%204x8%20ft%20sheet", 5498, new DateOnly(2026, 12, 15), "3/4 plywood 4x8 ft sheet" });

            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "greenmade-27",
                columns: new[] { "price_cents", "price_checked_on", "product_url" },
                values: new object[] { 799, new DateOnly(2026, 12, 15), "https://www.costco.com/CatalogSearch?keyword=greenmade+27+gallon+tote" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "hardware_products");

            migrationBuilder.DropColumn(
                name: "price_cents",
                table: "tote_models");

            migrationBuilder.DropColumn(
                name: "price_checked_on",
                table: "tote_models");

            migrationBuilder.DropColumn(
                name: "product_url",
                table: "tote_models");

            migrationBuilder.DropColumn(
                name: "home_depot_url",
                table: "lumber_stock_lengths");

            migrationBuilder.DropColumn(
                name: "lowes_url",
                table: "lumber_stock_lengths");

            migrationBuilder.DropColumn(
                name: "price_cents",
                table: "lumber_stock_lengths");

            migrationBuilder.DropColumn(
                name: "price_checked_on",
                table: "lumber_stock_lengths");

            migrationBuilder.DropColumn(
                name: "shop_name",
                table: "lumber_stock_lengths");
        }
    }
}
