using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLanguages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Languages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NativeName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Languages", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Languages_Code",
                table: "Languages",
                column: "Code",
                unique: true);

            DateTimeOffset createdAt = new(2026, 11, 30, 17, 34, 49, TimeSpan.Zero);
            migrationBuilder.InsertData(
                table: "Languages",
                columns: ["Id", "Code", "Name", "NativeName", "CreatedAt"],
                values: new object[,]
                {
                    { new Guid("019ad5c2-5a28-7000-8000-000000000001"), "en", "English", "English", createdAt },
                    { new Guid("019ad5c2-5a28-7000-8000-000000000002"), "ru", "Russian", "Русский", createdAt },
                    { new Guid("019ad5c2-5a28-7000-8000-000000000003"), "cs", "Czech", "Čeština", createdAt },
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Languages");
        }
    }
}
