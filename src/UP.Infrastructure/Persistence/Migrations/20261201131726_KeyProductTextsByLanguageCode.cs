using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class KeyProductTextsByLanguageCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(RekeyProductTextsSql("l.\"Id\"::text", "l.\"Code\""));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(RekeyProductTextsSql("l.\"Code\"", "l.\"Id\"::text"));
        }

        private static string RekeyProductTextsSql(string oldKey, string newKey)
        {
            string Rekey(string column) => $"""
                "{column}" = CASE WHEN p."{column}" IS NULL THEN NULL ELSE COALESCE((
                    SELECT hstore(array_agg({newKey}), array_agg(t.value))
                    FROM each(p."{column}") AS t
                    JOIN "Languages" AS l ON {oldKey} = t.key), ''::hstore) END
                """;

            return $"""
                UPDATE "Products" AS p SET
                    {Rekey("Name")},
                    {Rekey("SeoDescription")},
                    {Rekey("ShortDescription")},
                    {Rekey("From")},
                    {Rekey("To")};
                """;
        }
    }
}
