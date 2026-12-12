using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderItemDepartureDateAndTime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "DepartureDate",
                table: "OrderItems",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<TimeOnly>(
                name: "DepartureTime",
                table: "OrderItems",
                type: "time without time zone",
                nullable: false,
                defaultValue: new TimeOnly(0, 0, 0));

            migrationBuilder.Sql(
                """
                UPDATE "OrderItems"
                SET "DepartureDate" = ("StartsAt" AT TIME ZONE 'Europe/Prague')::date,
                    "DepartureTime" = ("StartsAt" AT TIME ZONE 'Europe/Prague')::time
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DepartureDate",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "DepartureTime",
                table: "OrderItems");
        }
    }
}
