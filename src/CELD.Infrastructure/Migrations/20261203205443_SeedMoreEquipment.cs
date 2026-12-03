using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CELD.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedMoreEquipment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "EquipmentItems",
                columns: new[] { "Id", "AssetTag", "CategoryId", "Name" },
                values: new object[,]
                {
                    { new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaab"), "LT-002", new Guid("11111111-1111-1111-1111-111111111111"), "Lenovo ThinkPad T14" },
                    { new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaac"), "LT-003", new Guid("11111111-1111-1111-1111-111111111111"), "HP EliteBook 840" },
                    { new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaad"), "LT-004", new Guid("11111111-1111-1111-1111-111111111111"), "MacBook Air M3" },
                    { new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaae"), "LT-005", new Guid("11111111-1111-1111-1111-111111111111"), "Dell XPS 13" },
                    { new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbba"), "CAM-002", new Guid("22222222-2222-2222-2222-222222222222"), "Sony Alpha A6400" },
                    { new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbc"), "CAM-003", new Guid("22222222-2222-2222-2222-222222222222"), "Nikon Z30" },
                    { new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbd"), "CAM-004", new Guid("22222222-2222-2222-2222-222222222222"), "GoPro Hero 13" },
                    { new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe"), "CAM-005", new Guid("22222222-2222-2222-2222-222222222222"), "DJI Pocket 3" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaab"));

            migrationBuilder.DeleteData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaac"));

            migrationBuilder.DeleteData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaad"));

            migrationBuilder.DeleteData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaae"));

            migrationBuilder.DeleteData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbba"));

            migrationBuilder.DeleteData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbc"));

            migrationBuilder.DeleteData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbd"));

            migrationBuilder.DeleteData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe"));
        }
    }
}
