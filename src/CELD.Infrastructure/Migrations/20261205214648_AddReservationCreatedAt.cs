using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CELD.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationCreatedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAtUtc",
                table: "Reservations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "Reservations" AS r
                SET "CreatedAtUtc" = (
                    SELECT MIN(e."OccurredAtUtc")
                    FROM "ReservationEvents" AS e
                    WHERE e."ReservationId" = r."Id"
                      AND e."EventType" = 'Created'
                )
                WHERE r."CreatedAtUtc" IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedAtUtc",
                table: "Reservations");
        }
    }
}
