using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CELD.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class OneActiveReservationPerEquipment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UX_Reservations_OneActivePerEquipment",
                table: "Reservations",
                column: "EquipmentItemId",
                unique: true,
                filter: "\"Status\" IN ('Reserved', 'CheckedOut')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Reservations_OneActivePerEquipment",
                table: "Reservations");
        }
    }
}
