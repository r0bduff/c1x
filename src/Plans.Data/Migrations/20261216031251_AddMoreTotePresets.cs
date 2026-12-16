using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMoreTotePresets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "tote_models",
                columns: new[] { "id", "brand", "created_at", "depth", "height_with_lid", "lip_height", "model", "nominal_gallons", "rim_thickness", "rim_width", "source_note", "store", "verified", "verified_by", "verified_on" },
                values: new object[,]
                {
                    { "commander-27", "Project Source", new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 1, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 30.625m, 14.5m, 12.875m, "Commander 27 gal", 27m, 1.25m, 20.625m, "Store listing size. Lip height and rim thickness are estimates; measure your own tote if it's a tight fit.", "Lowe's", false, null, null },
                    { "hdx-27", "HDX", new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 28.5m, 15.25m, 13.625m, "Tough Tote 27 gal", 27m, 1.25m, 19.625m, "Store listing size. Lip height and rim thickness are estimates; measure your own tote if it's a tight fit.", "Home Depot", false, null, null },
                    { "members-mark-27", "Member's Mark", new DateTimeOffset(new DateTime(2026, 12, 15, 0, 0, 2, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 30.625m, 14.5m, 12.875m, "27 gal", 27m, 1.25m, 20.625m, "Store listing size. Lip height and rim thickness are estimates; measure your own tote if it's a tight fit.", "Sam's Club", false, null, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "commander-27");

            migrationBuilder.DeleteData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "hdx-27");

            migrationBuilder.DeleteData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "members-mark-27");
        }
    }
}
