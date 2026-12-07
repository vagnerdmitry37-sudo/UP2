using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameMvpSchedulesToSchedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MvpSchedules_Products_ProductId",
                table: "MvpSchedules");

            migrationBuilder.DropPrimaryKey(
                name: "PK_MvpSchedules",
                table: "MvpSchedules");

            migrationBuilder.RenameTable(
                name: "MvpSchedules",
                newName: "Schedules");

            migrationBuilder.RenameIndex(
                name: "IX_MvpSchedules_ProductId",
                table: "Schedules",
                newName: "IX_Schedules_ProductId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Schedules",
                table: "Schedules",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Schedules_Products_ProductId",
                table: "Schedules",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Schedules_Products_ProductId",
                table: "Schedules");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Schedules",
                table: "Schedules");

            migrationBuilder.RenameTable(
                name: "Schedules",
                newName: "MvpSchedules");

            migrationBuilder.RenameIndex(
                name: "IX_Schedules_ProductId",
                table: "MvpSchedules",
                newName: "IX_MvpSchedules_ProductId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_MvpSchedules",
                table: "MvpSchedules",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_MvpSchedules_Products_ProductId",
                table: "MvpSchedules",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
