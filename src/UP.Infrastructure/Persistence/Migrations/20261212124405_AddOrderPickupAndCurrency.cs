using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderPickupAndCurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "Orders",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(
                """UPDATE "Orders" SET "CurrencyCode" = COALESCE((SELECT "Code" FROM "Currencies" WHERE "IsBase" LIMIT 1), '')""");

            migrationBuilder.AddColumn<string>(
                name: "DropoffAddress",
                table: "OrderItems",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "MeetingPointId",
                table: "OrderItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_MeetingPointId",
                table: "OrderItems",
                column: "MeetingPointId");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderItems_MeetingPoints_MeetingPointId",
                table: "OrderItems",
                column: "MeetingPointId",
                principalTable: "MeetingPoints",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderItems_MeetingPoints_MeetingPointId",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_MeetingPointId",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DropoffAddress",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "MeetingPointId",
                table: "OrderItems");
        }
    }
}
