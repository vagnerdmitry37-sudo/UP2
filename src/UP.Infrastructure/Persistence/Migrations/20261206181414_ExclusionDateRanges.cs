using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExclusionDateRanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "MvpSchedules"
                SET "Exclusions" = (
                    SELECT jsonb_agg((item - 'Date') || jsonb_build_object('From', item -> 'Date', 'To', item -> 'Date') ORDER BY position)
                    FROM jsonb_array_elements("Exclusions") WITH ORDINALITY AS element(item, position))
                WHERE jsonb_array_length("Exclusions") > 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "MvpSchedules"
                SET "Exclusions" = (
                    SELECT jsonb_agg(((item - 'From') - 'To') || jsonb_build_object('Date', day::date) ORDER BY position, day)
                    FROM jsonb_array_elements("Exclusions") WITH ORDINALITY AS element(item, position),
                        generate_series((item ->> 'From')::date, (item ->> 'To')::date, interval '1 day') AS day)
                WHERE jsonb_array_length("Exclusions") > 0;
                """);
        }
    }
}
