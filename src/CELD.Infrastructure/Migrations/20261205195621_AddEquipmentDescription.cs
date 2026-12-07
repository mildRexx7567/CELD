using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CELD.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEquipmentDescription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "EquipmentItems",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                column: "Description",
                value: "Laptop for academic work and productivity.");

            migrationBuilder.UpdateData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaab"),
                column: "Description",
                value: "Laptop for coursework and research.");

            migrationBuilder.UpdateData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaac"),
                column: "Description",
                value: "Laptop for presentations and academic projects.");

            migrationBuilder.UpdateData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaad"),
                column: "Description",
                value: "Laptop for academic and creative projects.");

            migrationBuilder.UpdateData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaae"),
                column: "Description",
                value: "Laptop for portable academic work.");

            migrationBuilder.UpdateData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbba"),
                column: "Description",
                value: "Camera for photography and multimedia assignments.");

            migrationBuilder.UpdateData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                column: "Description",
                value: "Camera for photography and video projects.");

            migrationBuilder.UpdateData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbc"),
                column: "Description",
                value: "Camera for video recording and content creation.");

            migrationBuilder.UpdateData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbd"),
                column: "Description",
                value: "Action camera for field recording and multimedia projects.");

            migrationBuilder.UpdateData(
                table: "EquipmentItems",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbe"),
                column: "Description",
                value: "Compact camera for video and multimedia projects.");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Description",
                table: "EquipmentItems");
        }
    }
}
