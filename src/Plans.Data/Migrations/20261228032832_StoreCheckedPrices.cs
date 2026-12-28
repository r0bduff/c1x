using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class StoreCheckedPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "brad-1-1-4in",
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 1148, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "closure-strip",
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/polycarbonate%20foam%20closure%20strip", "https://www.lowes.com/search?searchTerm=polycarbonate%20foam%20closure%20strip", 325, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "contact-cement",
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/contact%20cement%201%20qt", "https://www.lowes.com/search?searchTerm=contact%20cement%20quart", 2598, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "exterior-screw",
                columns: new[] { "box_size", "price_cents", "price_checked_on" },
                values: new object[] { 153, 1098, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "exterior-screw-3in",
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 1398, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "foam-weatherstrip",
                column: "price_checked_on",
                value: new DateOnly(2026, 12, 27));

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "pocket-screw-1-1-4in",
                columns: new[] { "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.lowes.com/search?searchTerm=Kreg%20pocket%20screws%201-1%2F4", 998, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "roofing-screw",
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/metal%20roofing%20screws%201-1%2F2%20in", "https://www.lowes.com/search?searchTerm=metal%20roofing%20screws%201-1%2F2%20in", 1698, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "saw-bolt",
                columns: new[] { "home_depot_url", "lowes_url", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/5%2F16%20x%203%20hex%20bolt", "https://www.lowes.com/search?searchTerm=5%2F16%20x%203%20hex%20bolt", new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "screw-2-5in",
                columns: new[] { "box_size", "price_cents", "price_checked_on" },
                values: new object[] { 85, 1048, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "screw-3in",
                columns: new[] { "box_size", "price_cents", "price_checked_on" },
                values: new object[] { 72, 1048, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "strap-hinge",
                column: "price_checked_on",
                value: new DateOnly(2026, 12, 27));

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wall-screw",
                columns: new[] { "box_size", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { 50, "https://www.lowes.com/search?searchTerm=GRK%20RSS%201%2F4%20x%203-1%2F2", 2671, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wood-glue",
                columns: new[] { "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.lowes.com/search?searchTerm=titebond%20wood%20glue%208%20oz", 498, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wood-screw-1-1-4in",
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 898, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wood-screw-1-5-8in",
                columns: new[] { "box_size", "price_cents", "price_checked_on" },
                values: new object[] { 175, 1398, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wood-screw-2in",
                columns: new[] { "box_size", "price_cents", "price_checked_on" },
                values: new object[] { 125, 1398, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "1x2" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 498, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "2x4" },
                columns: new[] { "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.lowes.com/search?searchTerm=2x4x8%20stud", 378, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 120m, "2x4" },
                columns: new[] { "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.lowes.com/search?searchTerm=2x4x10%20kiln%20dried%20lumber", 542, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 144m, "2x4" },
                columns: new[] { "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.lowes.com/search?searchTerm=2x4x12%20lumber", 572, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 192m, "2x4" },
                columns: new[] { "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.lowes.com/search?searchTerm=2x4x16%20kiln%20dried%20lumber", 758, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "2x4-treated" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 468, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 120m, "2x4-treated" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 778, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 144m, "2x4-treated" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 938, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 192m, "2x4-treated" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 1478, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "4x4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/4x4x8%20douglas%20fir", "https://www.lowes.com/search?searchTerm=4x4x8%20douglas%20fir", 1444, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "birch-plywood-3-4" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 8664, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cedar-1x2" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 474, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cedar-1x6" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 1827, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cedar-2x2" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 1628, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cedar-2x4" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 1798, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "hardboard-1-4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/1%2F4%20hardboard%20panel%204x8", "https://www.lowes.com/search?searchTerm=1%2F4%20hardboard%20panel%204x8", 2252, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "laminate" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 6976, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "mdf-3-4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/ultrastock%203%2F4%20MDF%204x8", "https://www.lowes.com/search?searchTerm=3%2F4%20MDF%20panel", 5098, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "pegboard-1-4" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 2598, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "plywood-1-2" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 4946, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "plywood-1-4" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 3000, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "plywood-3-4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/3%2F4%20sanded%20plywood%204x8", "https://www.lowes.com/search?searchTerm=3%2F4%20sanded%20plywood%204x8", 4977, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 72m, "poly-corrugated-6ft" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 3879, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "poly-corrugated-8ft" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 2898, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "commander-27",
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 898, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "hdx-27",
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 898, new DateOnly(2026, 12, 27) });

            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "members-mark-27",
                column: "price_checked_on",
                value: new DateOnly(2026, 12, 27));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "brad-1-1-4in",
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 598, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "closure-strip",
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/corrugated%20polycarbonate%20foam%20closure%20strip%2036%20in", "https://www.lowes.com/search?searchTerm=corrugated%20polycarbonate%20foam%20closure%20strip%2036%20in", 398, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "contact-cement",
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/contact%20cement%201%20gallon", "https://www.lowes.com/search?searchTerm=contact%20cement%201%20gallon", 3998, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "exterior-screw",
                columns: new[] { "box_size", "price_cents", "price_checked_on" },
                values: new object[] { 100, 1198, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "exterior-screw-3in",
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 1298, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "foam-weatherstrip",
                column: "price_checked_on",
                value: new DateOnly(2026, 12, 21));

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "pocket-screw-1-1-4in",
                columns: new[] { "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.lowes.com/search?searchTerm=%238%20x%201%201%2F4%20in%20coarse%20thread%20pocket%20screws", 798, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "roofing-screw",
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/%2310%20x%201%201%2F2%20in%20washered%20roofing%20screws%20for%20polycarbonate%20panels", "https://www.lowes.com/search?searchTerm=%2310%20x%201%201%2F2%20in%20washered%20roofing%20screws%20for%20polycarbonate%20panels", 1498, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "saw-bolt",
                columns: new[] { "home_depot_url", "lowes_url", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/5%2F16%20x%203%20in%20hex%20bolt%20with%20flat%20washers%20and%20nylon%20lock%20nut", "https://www.lowes.com/search?searchTerm=5%2F16%20x%203%20in%20hex%20bolt%20with%20flat%20washers%20and%20nylon%20lock%20nut", new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "screw-2-5in",
                columns: new[] { "box_size", "price_cents", "price_checked_on" },
                values: new object[] { 100, 998, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "screw-3in",
                columns: new[] { "box_size", "price_cents", "price_checked_on" },
                values: new object[] { 100, 1198, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "strap-hinge",
                column: "price_checked_on",
                value: new DateOnly(2026, 12, 21));

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wall-screw",
                columns: new[] { "box_size", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { 25, "https://www.lowes.com/search?searchTerm=1%2F4%20x%203%201%2F2%20in%20flat%20head%20structural%20screws", 2498, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wood-glue",
                columns: new[] { "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.lowes.com/search?searchTerm=waterproof%20wood%20glue%208%20fl%20oz", 598, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wood-screw-1-1-4in",
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 798, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wood-screw-1-5-8in",
                columns: new[] { "box_size", "price_cents", "price_checked_on" },
                values: new object[] { 100, 898, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "hardware_products",
                keyColumn: "id",
                keyValue: "wood-screw-2in",
                columns: new[] { "box_size", "price_cents", "price_checked_on" },
                values: new object[] { 100, 998, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "1x2" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 298, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "2x4" },
                columns: new[] { "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.lowes.com/search?searchTerm=2x4%208%20ft", 428, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 120m, "2x4" },
                columns: new[] { "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.lowes.com/search?searchTerm=2x4%2010%20ft", 698, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 144m, "2x4" },
                columns: new[] { "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.lowes.com/search?searchTerm=2x4%2012%20ft", 898, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 192m, "2x4" },
                columns: new[] { "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.lowes.com/search?searchTerm=2x4%2016%20ft", 1448, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "2x4-treated" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 698, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 120m, "2x4-treated" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 1098, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 144m, "2x4-treated" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 1398, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 192m, "2x4-treated" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 2098, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "4x4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/4x4%20untreated%20pine%208%20ft", "https://www.lowes.com/search?searchTerm=4x4%20untreated%20pine%208%20ft", 1298, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "birch-plywood-3-4" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 7498, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cedar-1x2" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 548, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cedar-1x6" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 1298, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cedar-2x2" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 898, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "cedar-2x4" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 1498, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "hardboard-1-4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/1%2F4%20hardboard%204x8%20ft%20sheet", "https://www.lowes.com/search?searchTerm=1%2F4%20hardboard%204x8%20ft%20sheet", 1898, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "laminate" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 7998, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "mdf-3-4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/3%2F4%20MDF%204x8%20ft%20sheet", "https://www.lowes.com/search?searchTerm=3%2F4%20MDF%204x8%20ft%20sheet", 4998, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "pegboard-1-4" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 2298, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "plywood-1-2" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 3998, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "plywood-1-4" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 2598, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "plywood-3-4" },
                columns: new[] { "home_depot_url", "lowes_url", "price_cents", "price_checked_on" },
                values: new object[] { "https://www.homedepot.com/s/3%2F4%20plywood%204x8%20ft%20sheet", "https://www.lowes.com/search?searchTerm=3%2F4%20plywood%204x8%20ft%20sheet", 5498, new DateOnly(2026, 12, 15) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 72m, "poly-corrugated-6ft" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 2498, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "lumber_stock_lengths",
                keyColumns: new[] { "length", "stock_id" },
                keyValues: new object[] { 96m, "poly-corrugated-8ft" },
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 3298, new DateOnly(2026, 12, 21) });

            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "commander-27",
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 998, new DateOnly(2026, 12, 16) });

            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "hdx-27",
                columns: new[] { "price_cents", "price_checked_on" },
                values: new object[] { 998, new DateOnly(2026, 12, 16) });

            migrationBuilder.UpdateData(
                table: "tote_models",
                keyColumn: "id",
                keyValue: "members-mark-27",
                column: "price_checked_on",
                value: new DateOnly(2026, 12, 16));
        }
    }
}
