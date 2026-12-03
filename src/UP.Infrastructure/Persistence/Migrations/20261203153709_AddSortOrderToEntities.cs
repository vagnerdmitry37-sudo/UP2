using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSortOrderToEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "Products",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "Orders",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "OrderItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "MeetingPoints",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "Languages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "Customers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "Currencies",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                UPDATE "Products" AS target
                SET "SortOrder" = numbered.position
                FROM (
                    SELECT "Id", ROW_NUMBER() OVER (ORDER BY "Id") - 1 AS position
                    FROM "Products"
                ) AS numbered
                WHERE target."Id" = numbered."Id";
                """);

            migrationBuilder.Sql("""
                UPDATE "Orders" AS target
                SET "SortOrder" = numbered.position
                FROM (
                    SELECT "Id", ROW_NUMBER() OVER (ORDER BY "CreatedAt" DESC, "Id" DESC) - 1 AS position
                    FROM "Orders"
                ) AS numbered
                WHERE target."Id" = numbered."Id";
                """);

            migrationBuilder.Sql("""
                UPDATE "OrderItems" AS target
                SET "SortOrder" = numbered.position
                FROM (
                    SELECT "Id", ROW_NUMBER() OVER (PARTITION BY "OrderId" ORDER BY "StartsAt", "Id") - 1 AS position
                    FROM "OrderItems"
                ) AS numbered
                WHERE target."Id" = numbered."Id";
                """);

            migrationBuilder.Sql("""
                UPDATE "MeetingPoints" AS target
                SET "SortOrder" = numbered.position
                FROM (
                    SELECT "Id", ROW_NUMBER() OVER (ORDER BY "Name" -> (SELECT "Code" FROM "Languages" WHERE "IsDefault" LIMIT 1), "Id") - 1 AS position
                    FROM "MeetingPoints"
                ) AS numbered
                WHERE target."Id" = numbered."Id";
                """);

            migrationBuilder.Sql("""
                UPDATE "Languages" AS target
                SET "SortOrder" = numbered.position
                FROM (
                    SELECT "Id", ROW_NUMBER() OVER (ORDER BY "IsDefault" DESC, "Code") - 1 AS position
                    FROM "Languages"
                ) AS numbered
                WHERE target."Id" = numbered."Id";
                """);

            migrationBuilder.Sql("""
                UPDATE "Customers" AS target
                SET "SortOrder" = numbered.position
                FROM (
                    SELECT "Id", ROW_NUMBER() OVER (ORDER BY "CreatedAt" DESC, "Id" DESC) - 1 AS position
                    FROM "Customers"
                ) AS numbered
                WHERE target."Id" = numbered."Id";
                """);

            migrationBuilder.Sql("""
                UPDATE "Currencies" AS target
                SET "SortOrder" = numbered.position
                FROM (
                    SELECT "Id", ROW_NUMBER() OVER (ORDER BY "IsBase" DESC, "Code") - 1 AS position
                    FROM "Currencies"
                ) AS numbered
                WHERE target."Id" = numbered."Id";
                """);

            migrationBuilder.Sql("""
                UPDATE "ProductPlanSteps" AS target
                SET "SortOrder" = numbered.position
                FROM (
                    SELECT "Id", ROW_NUMBER() OVER (PARTITION BY "ProductId" ORDER BY "SortOrder", "Id") - 1 AS position
                    FROM "ProductPlanSteps"
                ) AS numbered
                WHERE target."Id" = numbered."Id";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "MeetingPoints");

            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "Languages");

            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "Currencies");
        }
    }
}
