using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CELD.Infrastructure.Migrations
{
    public partial class ReservationLifecycle : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Reservations",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Reserved");

            migrationBuilder.AddColumn<Guid>(
                name: "ReservationId",
                table: "LendingTransactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Reservations_ValidStatus",
                table: "Reservations",
                sql: "\"Status\" IN ('Reserved', 'CheckedOut', 'Returned', 'Cancelled')");

            migrationBuilder.CreateIndex(
                name: "IX_LendingTransactions_EquipmentItemId",
                table: "LendingTransactions",
                column: "EquipmentItemId",
                unique: true,
                filter: "\"ReturnedUtc\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LendingTransactions_ReservationId",
                table: "LendingTransactions",
                column: "ReservationId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_LendingTransactions_Reservations_ReservationId",
                table: "LendingTransactions",
                column: "ReservationId",
                principalTable: "Reservations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                ALTER TABLE "Reservations"
                DROP CONSTRAINT "EX_Reservations_NoOverlap";
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "Reservations"
                ADD CONSTRAINT "EX_Reservations_NoOverlap"
                EXCLUDE USING gist (
                    "EquipmentItemId" WITH =,
                    tstzrange(
                        "ReservedFromUtc",
                        "ReservedUntilUtc",
                        '[)'
                    ) WITH &&
                )
                WHERE ("Status" IN ('Reserved', 'CheckedOut'));
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "Reservations"
                DROP CONSTRAINT "EX_Reservations_NoOverlap";
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "Reservations"
                ADD CONSTRAINT "EX_Reservations_NoOverlap"
                EXCLUDE USING gist (
                    "EquipmentItemId" WITH =,
                    tstzrange(
                        "ReservedFromUtc",
                        "ReservedUntilUtc",
                        '[)'
                    ) WITH &&
                );
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_LendingTransactions_Reservations_ReservationId",
                table: "LendingTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Reservations_ValidStatus",
                table: "Reservations");

            migrationBuilder.DropIndex(
                name: "IX_LendingTransactions_EquipmentItemId",
                table: "LendingTransactions");

            migrationBuilder.DropIndex(
                name: "IX_LendingTransactions_ReservationId",
                table: "LendingTransactions");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "ReservationId",
                table: "LendingTransactions");
        }
    }
}
