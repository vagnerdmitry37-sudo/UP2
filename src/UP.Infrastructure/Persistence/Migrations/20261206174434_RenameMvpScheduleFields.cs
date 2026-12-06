using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameMvpScheduleFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "DailyStartTimes",
                table: "MvpSchedules",
                newName: "DailyDepartureTimes");

            migrationBuilder.RenameColumn(
                name: "AvailableTo",
                table: "MvpSchedules",
                newName: "ActiveTo");

            migrationBuilder.RenameColumn(
                name: "AvailableFrom",
                table: "MvpSchedules",
                newName: "ActiveFrom");

            RenameDepartureTimeKey(migrationBuilder, "StartTime", "DepartureTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "DailyDepartureTimes",
                table: "MvpSchedules",
                newName: "DailyStartTimes");

            migrationBuilder.RenameColumn(
                name: "ActiveTo",
                table: "MvpSchedules",
                newName: "AvailableTo");

            migrationBuilder.RenameColumn(
                name: "ActiveFrom",
                table: "MvpSchedules",
                newName: "AvailableFrom");

            RenameDepartureTimeKey(migrationBuilder, "DepartureTime", "StartTime");
        }

        private static readonly string[] DepartureColumns = ["WeekdayDepartures", "DateDepartures", "Exclusions"];

        private static void RenameDepartureTimeKey(MigrationBuilder migrationBuilder, string oldKey, string newKey)
        {
            foreach (string column in DepartureColumns)
            {
                migrationBuilder.Sql($$"""
                    UPDATE "MvpSchedules"
                    SET "{{column}}" = (
                        SELECT jsonb_agg((item - '{{oldKey}}') || jsonb_build_object('{{newKey}}', item -> '{{oldKey}}') ORDER BY position)
                        FROM jsonb_array_elements("{{column}}") WITH ORDINALITY AS element(item, position))
                    WHERE jsonb_array_length("{{column}}") > 0;
                    """);
            }
        }
    }
}
