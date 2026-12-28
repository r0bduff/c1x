using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plans.Data.Migrations
{
    /// <inheritdoc />
    public partial class PaymentFailed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "payment_failed_at",
                table: "purchases",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "payment_failed_at",
                table: "purchases");
        }
    }
}
