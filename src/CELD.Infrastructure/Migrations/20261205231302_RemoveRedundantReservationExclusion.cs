using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CELD.Infrastructure.Migrations
{
    public partial class RemoveRedundantReservationExclusion : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "Reservations"
                DROP CONSTRAINT "EX_Reservations_NoOverlap";
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
    }
}
