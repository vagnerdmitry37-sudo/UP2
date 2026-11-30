using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductPrices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsBase",
                table: "Currencies",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                INSERT INTO "Currencies" ("Id", "Code", "Name", "Symbol", "CreatedAt")
                SELECT gen_random_uuid(), 'EUR', 'Euro', '€', now()
                WHERE NOT EXISTS (SELECT 1 FROM "Currencies");

                UPDATE "Currencies" SET "IsBase" = true
                WHERE "Id" = (SELECT "Id" FROM "Currencies" ORDER BY "CreatedAt", "Code" LIMIT 1);
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Currencies_IsBase",
                table: "Currencies",
                column: "IsBase",
                unique: true,
                filter: "\"IsBase\"");

            migrationBuilder.CreateTable(
                name: "ProductPrices",
                columns: table => new
                {
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrencyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductPrices", x => new { x.ProductId, x.CurrencyId });
                    table.ForeignKey(
                        name: "FK_ProductPrices_Currencies_CurrencyId",
                        column: x => x.CurrencyId,
                        principalTable: "Currencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductPrices_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductPrices_CurrencyId",
                table: "ProductPrices",
                column: "CurrencyId");

            migrationBuilder.Sql("""
                INSERT INTO "ProductPrices" ("ProductId", "CurrencyId", "Amount")
                SELECT product."Id", base."Id", product."Price"
                FROM "Products" product
                CROSS JOIN (SELECT "Id" FROM "Currencies" WHERE "IsBase") base;
                """);

            migrationBuilder.DropColumn(
                name: "Price",
                table: "Products");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Price",
                table: "Products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.Sql("""
                UPDATE "Products" product SET "Price" = price."Amount"
                FROM "ProductPrices" price
                JOIN "Currencies" currency ON currency."Id" = price."CurrencyId" AND currency."IsBase"
                WHERE price."ProductId" = product."Id";
                """);

            migrationBuilder.DropTable(
                name: "ProductPrices");

            migrationBuilder.DropIndex(
                name: "IX_Currencies_IsBase",
                table: "Currencies");

            migrationBuilder.DropColumn(
                name: "IsBase",
                table: "Currencies");
        }
    }
}
