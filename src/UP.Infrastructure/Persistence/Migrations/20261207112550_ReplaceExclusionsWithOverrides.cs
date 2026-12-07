using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceExclusionsWithOverrides : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Exclusions",
                table: "MvpSchedules",
                newName: "Overrides");

            migrationBuilder.Sql("""
                UPDATE "MvpSchedules"
                SET "Overrides" = COALESCE((
                    SELECT jsonb_agg(jsonb_build_object('From', item -> 'From', 'To', item -> 'To', 'DepartureTimes', '[]'::jsonb) ORDER BY position)
                    FROM jsonb_array_elements("Overrides") WITH ORDINALITY AS element(item, position)
                    WHERE item -> 'DepartureTime' IS NULL OR item -> 'DepartureTime' = 'null'::jsonb), '[]'::jsonb)
                WHERE jsonb_array_length("Overrides") > 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "MvpSchedules"
                SET "Overrides" = COALESCE((
                    SELECT jsonb_agg(jsonb_build_object('From', item -> 'From', 'To', item -> 'To', 'DepartureTime', NULL) ORDER BY position)
                    FROM jsonb_array_elements("Overrides") WITH ORDINALITY AS element(item, position)
                    WHERE jsonb_array_length(item -> 'DepartureTimes') = 0), '[]'::jsonb)
                WHERE jsonb_array_length("Overrides") > 0;
                """);

            migrationBuilder.RenameColumn(
                name: "Overrides",
                table: "MvpSchedules",
                newName: "Exclusions");
        }
    }
}
