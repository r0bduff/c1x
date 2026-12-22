using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class DevicePurchases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "device_purchases",
                columns: table => new
                {
                    device_id = table.Column<long>(type: "bigint", nullable: false),
                    purchase_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_device_purchases", x => new { x.device_id, x.purchase_id });
                    table.ForeignKey(
                        name: "fk_device_purchases_devices",
                        column: x => x.device_id,
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_device_purchases_purchases",
                        column: x => x.purchase_id,
                        principalTable: "purchases",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_device_purchases_purchase_id",
                table: "device_purchases",
                column: "purchase_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "device_purchases");
        }
    }
}
