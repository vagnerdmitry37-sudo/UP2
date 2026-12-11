using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameLanguagesToContentLanguages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(name: "Languages", newName: "ContentLanguages");

            migrationBuilder.Sql("ALTER TABLE \"ContentLanguages\" RENAME CONSTRAINT \"PK_Languages\" TO \"PK_ContentLanguages\";");

            migrationBuilder.RenameIndex(
                name: "IX_Languages_Code",
                table: "ContentLanguages",
                newName: "IX_ContentLanguages_Code");

            migrationBuilder.RenameIndex(
                name: "IX_Languages_IsDefault",
                table: "ContentLanguages",
                newName: "IX_ContentLanguages_IsDefault");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "IX_ContentLanguages_IsDefault",
                table: "ContentLanguages",
                newName: "IX_Languages_IsDefault");

            migrationBuilder.RenameIndex(
                name: "IX_ContentLanguages_Code",
                table: "ContentLanguages",
                newName: "IX_Languages_Code");

            migrationBuilder.Sql("ALTER TABLE \"ContentLanguages\" RENAME CONSTRAINT \"PK_ContentLanguages\" TO \"PK_Languages\";");

            migrationBuilder.RenameTable(name: "ContentLanguages", newName: "Languages");
        }
    }
}
