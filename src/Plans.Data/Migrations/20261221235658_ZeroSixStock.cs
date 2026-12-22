using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class ZeroSixStock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "glazing",
                table: "lumber_stock",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wall-screw",
                columns: new[] { "home_depot_url", "lowes_url", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/1%2F4%20x%203%201%2F2%20in%20flat%20head%20structural%20screws", "https://www.lowes.com/search?searchTerm=1%2F4%20x%203%201%2F2%20in%20flat%20head%20structural%20screws", new DateOnly(2026, 12, 21) });

            migrationBuilder.InsertData(
                table: "hardware_products",
                columns: new[] { "id", "box_size", "created_at", "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[,]
                {
                    { "brad-1-1-4in", 1000, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/18%20gauge%201%201%2F4%20in%20brad%20nails", "https://www.lowes.com/search?searchTerm=18%20gauge%201%201%2F4%20in%20brad%20nails", 598, new DateOnly(2026, 12, 21) },
                    { "closure-strip", null, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/corrugated%20polycarbonate%20foam%20closure%20strip%2036%20in", "https://www.lowes.com/search?searchTerm=corrugated%20polycarbonate%20foam%20closure%20strip%2036%20in", 398, new DateOnly(2026, 12, 21) },
                    { "contact-cement", null, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/contact%20cement%201%20gallon", "https://www.lowes.com/search?searchTerm=contact%20cement%201%20gallon", 3998, new DateOnly(2026, 12, 21) },
                    { "exterior-screw", 100, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/%238%20x%201%205%2F8%20in%20exterior%20screws", "https://www.lowes.com/search?searchTerm=%238%20x%201%205%2F8%20in%20exterior%20screws", 1198, new DateOnly(2026, 12, 21) },
                    { "exterior-screw-3in", 50, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/%2310%20x%203%20in%20exterior%20screws", "https://www.lowes.com/search?searchTerm=%2310%20x%203%20in%20exterior%20screws", 1298, new DateOnly(2026, 12, 21) },
                    { "foam-weatherstrip", null, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/3%2F8%20in%20closed%20cell%20foam%20weatherstrip", "https://www.lowes.com/search?searchTerm=3%2F8%20in%20closed%20cell%20foam%20weatherstrip", 0, new DateOnly(2026, 12, 21) },
                    { "pocket-screw-1-1-4in", 100, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/%238%20x%201%201%2F4%20in%20coarse%20thread%20pocket%20screws", "https://www.lowes.com/search?searchTerm=%238%20x%201%201%2F4%20in%20coarse%20thread%20pocket%20screws", 798, new DateOnly(2026, 12, 21) },
                    { "roofing-screw", 100, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/%2310%20x%201%201%2F2%20in%20washered%20roofing%20screws%20for%20polycarbonate%20panels", "https://www.lowes.com/search?searchTerm=%2310%20x%201%201%2F2%20in%20washered%20roofing%20screws%20for%20polycarbonate%20panels", 1498, new DateOnly(2026, 12, 21) },
                    { "saw-bolt", null, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/5%2F16%20x%203%20in%20hex%20bolt%20with%20flat%20washers%20and%20nylon%20lock%20nut", "https://www.lowes.com/search?searchTerm=5%2F16%20x%203%20in%20hex%20bolt%20with%20flat%20washers%20and%20nylon%20lock%20nut", 150, new DateOnly(2026, 12, 21) },
                    { "strap-hinge", null, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/4%20in%20galvanized%20T-hinge", "https://www.lowes.com/search?searchTerm=4%20in%20galvanized%20T-hinge", 648, new DateOnly(2026, 12, 21) },
                    { "wood-glue", null, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/waterproof%20wood%20glue%208%20fl%20oz", "https://www.lowes.com/search?searchTerm=waterproof%20wood%20glue%208%20fl%20oz", 598, new DateOnly(2026, 12, 21) },
                    { "wood-screw-1-1-4in", 100, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/%238%20x%201%201%2F4%20in%20wood%20screws", "https://www.lowes.com/search?searchTerm=%238%20x%201%201%2F4%20in%20wood%20screws", 798, new DateOnly(2026, 12, 21) },
                    { "wood-screw-1-5-8in", 100, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/%238%20x%201%205%2F8%20in%20wood%20screws", "https://www.lowes.com/search?searchTerm=%238%20x%201%205%2F8%20in%20wood%20screws", 898, new DateOnly(2026, 12, 21) },
                    { "wood-screw-2in", 100, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "https://www.homedepot.com/s/%238%20x%202%20in%20flat%20head%20wood%20screws", "https://www.lowes.com/search?searchTerm=%238%20x%202%20in%20flat%20head%20wood%20screws", 998, new DateOnly(2026, 12, 21) }
                });

            migrationBuilder.InsertData(
                table: "lumber_stock",
                columns: new[] { "id", "actual_thickness", "actual_width", "created_at", "display_name", "treated" },
                values: new object[,]
                {
                    { "1x2", 0.75m, 1.5m, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "1x2 (untreated pine)", false },
                    { "4x4", 3.5m, 3.5m, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "4x4 (untreated pine)", false }
                });

            migrationBuilder.InsertData(
                table: "lumber_stock",
                columns: new[] { "id", "actual_thickness", "actual_width", "created_at", "display_name", "kind", "treated" },
                values: new object[] { "birch-plywood-3-4", 0.71875m, 48m, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "3/4 birch plywood", "sheet", false });

            migrationBuilder.InsertData(
                table: "lumber_stock",
                columns: new[] { "id", "actual_thickness", "actual_width", "created_at", "display_name", "treated" },
                values: new object[,]
                {
                    { "cedar-1x2", 0.75m, 1.5m, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "1x2 cedar", false },
                    { "cedar-1x6", 0.75m, 5.5m, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "1x6 cedar", false },
                    { "cedar-2x2", 1.5m, 1.5m, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "2x2 cedar", false },
                    { "cedar-2x4", 1.5m, 3.5m, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "2x4 cedar", false }
                });

            migrationBuilder.InsertData(
                table: "lumber_stock",
                columns: new[] { "id", "actual_thickness", "actual_width", "created_at", "display_name", "kind", "treated" },
                values: new object[,]
                {
                    { "laminate", 0.0625m, 48m, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Plastic laminate", "sheet", false },
                    { "mdf-3-4", 0.75m, 48m, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "3/4 MDF", "sheet", false }
                });

            migrationBuilder.InsertData(
                table: "lumber_stock",
                columns: new[] { "id", "actual_thickness", "actual_width", "created_at", "display_name", "glazing", "kind", "treated" },
                values: new object[,]
                {
                    { "poly-corrugated-6ft", 0.5m, 26m, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Corrugated polycarbonate roof panel, 26 in x 6 ft", true, "sheet", false },
                    { "poly-corrugated-8ft", 0.5m, 26m, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Corrugated polycarbonate roof panel, 26 in x 8 ft", true, "sheet", false }
                });

            migrationBuilder.InsertData(
                table: "lumber_stock_lengths",
                columns: new[] { "length", "stock_id", "home_depot_url", "lowes_url", "price_cents", "price_checked_on", "shop_name" },
                values: new object[,]
                {
                    { 96m, "1x2", "https://www.homedepot.com/s/1x2%20untreated%20pine%208%20ft", "https://www.lowes.com/search?searchTerm=1x2%20untreated%20pine%208%20ft", 298, new DateOnly(2026, 12, 21), "1x2 untreated pine 8 ft" },
                    { 96m, "4x4", "https://www.homedepot.com/s/4x4%20untreated%20pine%208%20ft", "https://www.lowes.com/search?searchTerm=4x4%20untreated%20pine%208%20ft", 1298, new DateOnly(2026, 12, 21), "4x4 untreated pine 8 ft" },
                    { 96m, "birch-plywood-3-4", "https://www.homedepot.com/s/3%2F4%20birch%20plywood%204x8%20ft%20sheet", "https://www.lowes.com/search?searchTerm=3%2F4%20birch%20plywood%204x8%20ft%20sheet", 7498, new DateOnly(2026, 12, 21), "3/4 birch plywood 4x8 ft sheet" },
                    { 96m, "cedar-1x2", "https://www.homedepot.com/s/1x2%20cedar%208%20ft", "https://www.lowes.com/search?searchTerm=1x2%20cedar%208%20ft", 548, new DateOnly(2026, 12, 21), "1x2 cedar 8 ft" },
                    { 96m, "cedar-1x6", "https://www.homedepot.com/s/1x6%20cedar%208%20ft", "https://www.lowes.com/search?searchTerm=1x6%20cedar%208%20ft", 1298, new DateOnly(2026, 12, 21), "1x6 cedar 8 ft" },
                    { 96m, "cedar-2x2", "https://www.homedepot.com/s/2x2%20cedar%208%20ft", "https://www.lowes.com/search?searchTerm=2x2%20cedar%208%20ft", 898, new DateOnly(2026, 12, 21), "2x2 cedar 8 ft" },
                    { 96m, "cedar-2x4", "https://www.homedepot.com/s/2x4%20cedar%208%20ft", "https://www.lowes.com/search?searchTerm=2x4%20cedar%208%20ft", 1498, new DateOnly(2026, 12, 21), "2x4 cedar 8 ft" },
                    { 96m, "laminate", "https://www.homedepot.com/s/Plastic%20laminate%204x8%20ft%20sheet", "https://www.lowes.com/search?searchTerm=Plastic%20laminate%204x8%20ft%20sheet", 7998, new DateOnly(2026, 12, 21), "Plastic laminate 4x8 ft sheet" },
                    { 96m, "mdf-3-4", "https://www.homedepot.com/s/3%2F4%20MDF%204x8%20ft%20sheet", "https://www.lowes.com/search?searchTerm=3%2F4%20MDF%204x8%20ft%20sheet", 4998, new DateOnly(2026, 12, 21), "3/4 MDF 4x8 ft sheet" },
                    { 72m, "poly-corrugated-6ft", "https://www.homedepot.com/s/Corrugated%20polycarbonate%20roof%20panel%2C%2026%20in%20x%206%20ft", "https://www.lowes.com/search?searchTerm=Corrugated%20polycarbonate%20roof%20panel%2C%2026%20in%20x%206%20ft", 2498, new DateOnly(2026, 12, 21), "Corrugated polycarbonate roof panel, 26 in x 6 ft" },
                    { 96m, "poly-corrugated-8ft", "https://www.homedepot.com/s/Corrugated%20polycarbonate%20roof%20panel%2C%2026%20in%20x%208%20ft", "https://www.lowes.com/search?searchTerm=Corrugated%20polycarbonate%20roof%20panel%2C%2026%20in%20x%208%20ft", 3298, new DateOnly(2026, 12, 21), "Corrugated polycarbonate roof panel, 26 in x 8 ft" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "brad-1-1-4in");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "closure-strip");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "contact-cement");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "exterior-screw");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "exterior-screw-3in");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "foam-weatherstrip");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "pocket-screw-1-1-4in");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "roofing-screw");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "saw-bolt");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "strap-hinge");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wood-glue");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wood-screw-1-1-4in");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wood-screw-1-5-8in");

            migrationBuilder.DeleteData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wood-screw-2in");

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "1x2" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "4x4" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "birch-plywood-3-4" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cedar-1x2" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cedar-1x6" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cedar-2x2" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cedar-2x4" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "laminate" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "mdf-3-4" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 72m, "poly-corrugated-6ft" });

            migrationBuilder.DeleteData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "poly-corrugated-8ft" });

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "1x2");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "4x4");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "birch-plywood-3-4");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "cedar-1x2");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "cedar-1x6");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "cedar-2x2");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "cedar-2x4");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "laminate");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "mdf-3-4");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "poly-corrugated-6ft");

            migrationBuilder.DeleteData(
                table: "lumber_stock",
                keyColumn: "id",
                keyValue: "poly-corrugated-8ft");

            migrationBuilder.DropColumn(
                name: "glazing",
                table: "lumber_stock");

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wall-screw",
                columns: new[] { "home_depot_url", "lowes_url", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/1%2F4%20x%203%201%2F2%20in%20structural%20screws", "https://www.lowes.com/search?searchTerm=1%2F4%20x%203%201%2F2%20in%20structural%20screws", new DateOnly(2026, 12, 15) });
        }
    }
}
