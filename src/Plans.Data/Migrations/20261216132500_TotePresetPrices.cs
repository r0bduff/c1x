using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class TotePresetPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "commander-27",
                columns: new[] { "price_cents", "price_checked_on", "product_url" },
                values: new object[] { 998, new DateOnly(2026, 12, 16), "https://www.lowes.com/search?searchTerm=Project%20Source%20Commander%2027%20gallon%20tote" });

            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "hdx-27",
                columns: new[] { "price_cents", "price_checked_on", "product_url" },
                values: new object[] { 998, new DateOnly(2026, 12, 16), "https://www.homedepot.com/s/HDX%2027%20gal%20tough%20tote" });

            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "members-mark-27",
                columns: new[] { "price_cents", "price_checked_on", "product_url" },
                values: new object[] { 798, new DateOnly(2026, 12, 16), "https://www.samsclub.com/s/members%20mark%2027%20gallon%20storage%20tote" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "commander-27",
                columns: new[] { "price_cents", "price_checked_on", "product_url" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "hdx-27",
                columns: new[] { "price_cents", "price_checked_on", "product_url" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "members-mark-27",
                columns: new[] { "price_cents", "price_checked_on", "product_url" },
                values: new object[] { null, null, null });
        }
    }
}
