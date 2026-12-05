using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceAvailableDaysWithDepartures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Departures",
                table: "Products",
                type: "jsonb",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "Products"
                SET "Departures" = (
                    SELECT jsonb_agg(jsonb_build_object('Day', day, 'StartTime', NULL))
                    FROM unnest("AvailableDays") AS day);
                """);

            migrationBuilder.DropColumn(
                name: "AvailableDays",
                table: "Products");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Departures",
                table: "Products");

            migrationBuilder.AddColumn<string[]>(
                name: "AvailableDays",
                table: "Products",
                type: "text[]",
                nullable: false,
                defaultValueSql: "ARRAY['Monday','Tuesday','Wednesday','Thursday','Friday','Saturday','Sunday']::text[]");
        }
    }
}
