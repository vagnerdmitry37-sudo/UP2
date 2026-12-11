using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReplacePlanStepTimesWithDuration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DurationMinutes",
                table: "PlanSteps",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "PlanSteps" AS step
                SET "DurationMinutes" = (CASE
                    WHEN timed."NextStartTime" > step."StartTime"
                        THEN EXTRACT(EPOCH FROM timed."NextStartTime" - step."StartTime") / 60
                    WHEN step."EndTime" > step."StartTime"
                        THEN EXTRACT(EPOCH FROM step."EndTime" - step."StartTime") / 60
                END)::integer
                FROM (
                    SELECT "Id", LEAD("StartTime") OVER (PARTITION BY "ProductId" ORDER BY "SortOrder", "Id") AS "NextStartTime"
                    FROM "PlanSteps"
                    WHERE "StartTime" IS NOT NULL
                ) AS timed
                WHERE step."Id" = timed."Id";
                """);

            migrationBuilder.DropColumn(
                name: "DurationMinutes",
                table: "Schedules");

            migrationBuilder.DropColumn(
                name: "EndTime",
                table: "PlanSteps");

            migrationBuilder.DropColumn(
                name: "StartTime",
                table: "PlanSteps");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DurationMinutes",
                table: "PlanSteps");

            migrationBuilder.AddColumn<int>(
                name: "DurationMinutes",
                table: "Schedules",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "EndTime",
                table: "PlanSteps",
                type: "time without time zone",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "StartTime",
                table: "PlanSteps",
                type: "time without time zone",
                nullable: true);
        }
    }
}
