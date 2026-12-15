using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MicroMob.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddVehiclesAndSpaceType : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrentVehicleType",
                table: "Spaces");

            migrationBuilder.AlterColumn<int>(
                name: "AllowedVehicleType",
                table: "Spaces",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AddColumn<long>(
                name: "ParkedVehicleId",
                table: "Spaces",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SpaceType",
                table: "Spaces",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.Sql(
                "UPDATE \"Spaces\" SET \"SpaceType\" = 2, \"AllowedVehicleType\" = NULL WHERE \"AllowedVehicleType\" IN (3, 4);");

            migrationBuilder.Sql(
                "UPDATE \"Spaces\" SET \"IsOccupied\" = 0, \"ParkedVehicleId\" = NULL WHERE \"IsOccupied\" = 1;");

            migrationBuilder.CreateTable(
                name: "Vehicles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Category = table.Column<int>(type: "INTEGER", nullable: false),
                    Model = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    SerialCode = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    BatteryLevel = table.Column<int>(type: "INTEGER", nullable: true),
                    IsElectric = table.Column<bool>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vehicles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Spaces_ParkedVehicleId",
                table: "Spaces",
                column: "ParkedVehicleId",
                unique: true,
                filter: "\"ParkedVehicleId\" IS NOT NULL AND \"IsActive\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_SerialCode",
                table: "Vehicles",
                column: "SerialCode",
                unique: true,
                filter: "\"IsActive\" = 1");

            migrationBuilder.AddForeignKey(
                name: "FK_Spaces_Vehicles_ParkedVehicleId",
                table: "Spaces",
                column: "ParkedVehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Spaces_Vehicles_ParkedVehicleId",
                table: "Spaces");

            migrationBuilder.DropTable(
                name: "Vehicles");

            migrationBuilder.DropIndex(
                name: "IX_Spaces_ParkedVehicleId",
                table: "Spaces");

            migrationBuilder.DropColumn(
                name: "ParkedVehicleId",
                table: "Spaces");

            migrationBuilder.DropColumn(
                name: "SpaceType",
                table: "Spaces");

            migrationBuilder.AddColumn<int>(
                name: "CurrentVehicleType",
                table: "Spaces",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "AllowedVehicleType",
                table: "Spaces",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);
        }
    }
}
