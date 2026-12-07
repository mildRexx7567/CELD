using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CELD.Infrastructure.Migrations
{
    public partial class PreventOverlappingReservations : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE EXTENSION IF NOT EXISTS btree_gist;
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "Reservations"
                ADD CONSTRAINT "CK_Reservations_ValidPeriod"
                CHECK ("ReservedFromUtc" < "ReservedUntilUtc");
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
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "Reservations"
                DROP CONSTRAINT "EX_Reservations_NoOverlap";
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "Reservations"
                DROP CONSTRAINT "CK_Reservations_ValidPeriod";
                """);
        }
    }
}
