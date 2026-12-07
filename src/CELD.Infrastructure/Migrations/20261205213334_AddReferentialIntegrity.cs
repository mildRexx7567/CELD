using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CELD.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReferentialIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Users_StudentNumber",
                table: "Users",
                column: "StudentNumber");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_StudentNumber",
                table: "Reservations",
                column: "StudentNumber");

            migrationBuilder.CreateIndex(
                name: "IX_LendingTransactions_StudentNumber",
                table: "LendingTransactions",
                column: "StudentNumber");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentItems_CategoryId",
                table: "EquipmentItems",
                column: "CategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_EquipmentItems_EquipmentCategories_CategoryId",
                table: "EquipmentItems",
                column: "CategoryId",
                principalTable: "EquipmentCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LendingTransactions_EquipmentItems_EquipmentItemId",
                table: "LendingTransactions",
                column: "EquipmentItemId",
                principalTable: "EquipmentItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LendingTransactions_Students_StudentNumber",
                table: "LendingTransactions",
                column: "StudentNumber",
                principalTable: "Students",
                principalColumn: "StudentNumber",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Reservations_EquipmentItems_EquipmentItemId",
                table: "Reservations",
                column: "EquipmentItemId",
                principalTable: "EquipmentItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Reservations_Students_StudentNumber",
                table: "Reservations",
                column: "StudentNumber",
                principalTable: "Students",
                principalColumn: "StudentNumber",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Students_StudentNumber",
                table: "Users",
                column: "StudentNumber",
                principalTable: "Students",
                principalColumn: "StudentNumber",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EquipmentItems_EquipmentCategories_CategoryId",
                table: "EquipmentItems");

            migrationBuilder.DropForeignKey(
                name: "FK_LendingTransactions_EquipmentItems_EquipmentItemId",
                table: "LendingTransactions");

            migrationBuilder.DropForeignKey(
                name: "FK_LendingTransactions_Students_StudentNumber",
                table: "LendingTransactions");

            migrationBuilder.DropForeignKey(
                name: "FK_Reservations_EquipmentItems_EquipmentItemId",
                table: "Reservations");

            migrationBuilder.DropForeignKey(
                name: "FK_Reservations_Students_StudentNumber",
                table: "Reservations");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Students_StudentNumber",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_StudentNumber",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Reservations_StudentNumber",
                table: "Reservations");

            migrationBuilder.DropIndex(
                name: "IX_LendingTransactions_StudentNumber",
                table: "LendingTransactions");

            migrationBuilder.DropIndex(
                name: "IX_EquipmentItems_CategoryId",
                table: "EquipmentItems");
        }
    }
}
