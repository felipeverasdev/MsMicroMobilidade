using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MicroMob.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddVehicleCurrentUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "CurrentUserId",
                table: "Vehicles",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_CurrentUserId",
                table: "Vehicles",
                column: "CurrentUserId",
                unique: true,
                filter: "\"CurrentUserId\" IS NOT NULL AND \"IsActive\" = 1");

            migrationBuilder.AddForeignKey(
                name: "FK_Vehicles_Users_CurrentUserId",
                table: "Vehicles",
                column: "CurrentUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Vehicles_Users_CurrentUserId",
                table: "Vehicles");

            migrationBuilder.DropIndex(
                name: "IX_Vehicles_CurrentUserId",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "CurrentUserId",
                table: "Vehicles");
        }
    }
}
