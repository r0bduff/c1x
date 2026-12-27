using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class WorkbenchVersionTwo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "hardware_products",
                columns: new[] { "id", "box_size", "created_at", "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "exterior-screw-3-1-2in", 53, new DateTimeOffset(new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/p/Grip-Rite-10-x-3-1-2-in-2-Phillips-Bugle-Head-Coarse-Thread-Coated-Exterior-Wood-Screws-1lb-Box-PTN312S1/100161193", "https://www.lowes.com/search?searchTerm=%2310%20x%203%201%2F2%20in%20wood%20deck%20screws", 997, new DateOnly(2026, 12, 26) });

            migrationBuilder.InsertData(
                table: "lumber_stock",
                columns: new[] { "id", "actual_thickness", "actual_width", "created_at", "display_name", "kind", "treated" },
                values: new object[] { "cabinet-plywood-3-4", 0.71875m, 48m, new DateTimeOffset(new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "3/4 cabinet plywood", "sheet", false });

            migrationBuilder.InsertData(
                table: "lumber_stock_lengths",
                columns: new[] { "length", "stock_id", "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { 96m, "cabinet-plywood-3-4", "https://www.homedepot.com/p/23-32-in-x-4-ft-x-8-ft-Cabinet-Grade-Plywood-Panel-Actual-0-688-in-x-48-in-x-96-in-1077486/302610611", "https://www.lowes.com/search?searchTerm=3%2F4%20cabinet%20plywood%204x8", 4977, new DateOnly(2026, 12, 26), "3/4\" cabinet plywood 4x8 ft sheet" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "exterior-screw-3-1-2in");

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cabinet-plywood-3-4" });

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "cabinet-plywood-3-4");
        }
    }
}
