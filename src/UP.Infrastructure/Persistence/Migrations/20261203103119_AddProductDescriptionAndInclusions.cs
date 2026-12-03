using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductDescriptionAndInclusions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Dictionary<string, string>>(
                name: "Description",
                table: "Products",
                type: "hstore",
                nullable: false,
                defaultValueSql: "''::hstore");

            migrationBuilder.AddColumn<Dictionary<string, string>>(
                name: "Included",
                table: "Products",
                type: "hstore",
                nullable: false,
                defaultValueSql: "''::hstore");

            migrationBuilder.AddColumn<Dictionary<string, string>>(
                name: "NotIncluded",
                table: "Products",
                type: "hstore",
                nullable: false,
                defaultValueSql: "''::hstore");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Description",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Included",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "NotIncluded",
                table: "Products");
        }
    }
}
