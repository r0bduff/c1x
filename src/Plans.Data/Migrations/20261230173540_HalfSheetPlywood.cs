using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class HalfSheetPlywood : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "lumber_stock_lengths",
                columns: new[] { "length", "stock_id", "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[] { 48m, "cabinet-plywood-3-4", "https://www.homedepot.com/p/3-4-in-x-4-ft-x-4-ft-B-C-Plywood-Project-Panel-00123/206211955", "https://www.lowes.com/pd/3-4-in-Common-Fir-Sanded-Plywood-Application-as-4-x-4/50080988", 4132, new DateOnly(2026, 12, 26), "3/4\" sanded plywood 4x4 ft sheet" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 48m, "cabinet-plywood-3-4" });
        }
    }
}
