using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MicroMob.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddUserStationRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "UserId",
                table: "Stations",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateIndex(
                name: "IX_Stations_UserId",
                table: "Stations",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Stations_Users_UserId",
                table: "Stations",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Stations_Users_UserId",
                table: "Stations");

            migrationBuilder.DropIndex(
                name: "IX_Stations_UserId",
                table: "Stations");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Stations");
        }
    }
}
