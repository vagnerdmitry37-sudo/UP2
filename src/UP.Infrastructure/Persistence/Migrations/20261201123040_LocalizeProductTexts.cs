using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LocalizeProductTexts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:hstore", ",,");

            migrationBuilder.Sql("""
                ALTER TABLE "Products"
                    ADD "NameTexts" hstore,
                    ADD "SeoDescriptionTexts" hstore,
                    ADD "ShortDescriptionTexts" hstore,
                    ADD "FromTexts" hstore,
                    ADD "ToTexts" hstore;

                UPDATE "Products" AS p SET
                    "NameTexts" = hstore(d."Id"::text, p."Name"),
                    "SeoDescriptionTexts" = hstore(d."Id"::text, p."SeoDescription"),
                    "ShortDescriptionTexts" = CASE
                        WHEN p."ShortDescription" <> '' THEN hstore(d."Id"::text, p."ShortDescription")
                        ELSE ''::hstore END,
                    "FromTexts" = CASE
                        WHEN p."Type" <> 'IndividualTransfer' THEN NULL
                        WHEN p."Route_From" IS NULL THEN ''::hstore
                        ELSE hstore(d."Id"::text, p."Route_From") END,
                    "ToTexts" = CASE
                        WHEN p."Type" <> 'IndividualTransfer' THEN NULL
                        WHEN p."Route_To" IS NULL THEN ''::hstore
                        ELSE hstore(d."Id"::text, p."Route_To") END
                FROM (SELECT "Id" FROM "Languages" WHERE "IsDefault") AS d;

                UPDATE "Products" AS p SET
                    "NameTexts" = p."NameTexts" || t.names,
                    "SeoDescriptionTexts" = p."SeoDescriptionTexts" || t.seo_descriptions,
                    "ShortDescriptionTexts" = p."ShortDescriptionTexts" || t.short_descriptions,
                    "FromTexts" = p."FromTexts" || t.froms,
                    "ToTexts" = p."ToTexts" || t.tos
                FROM (
                    SELECT
                        "ProductId",
                        hstore(array_agg("LanguageId"::text), array_agg("Name")) AS names,
                        hstore(array_agg("LanguageId"::text), array_agg("SeoDescription")) AS seo_descriptions,
                        COALESCE(hstore(
                            array_agg("LanguageId"::text) FILTER (WHERE "ShortDescription" <> ''),
                            array_agg("ShortDescription") FILTER (WHERE "ShortDescription" <> '')), ''::hstore) AS short_descriptions,
                        COALESCE(hstore(
                            array_agg("LanguageId"::text) FILTER (WHERE "Route_From" IS NOT NULL),
                            array_agg("Route_From") FILTER (WHERE "Route_From" IS NOT NULL)), ''::hstore) AS froms,
                        COALESCE(hstore(
                            array_agg("LanguageId"::text) FILTER (WHERE "Route_To" IS NOT NULL),
                            array_agg("Route_To") FILTER (WHERE "Route_To" IS NOT NULL)), ''::hstore) AS tos
                    FROM "ProductTranslations"
                    GROUP BY "ProductId") AS t
                WHERE p."Id" = t."ProductId";

                ALTER TABLE "Products"
                    DROP COLUMN "Name",
                    DROP COLUMN "SeoDescription",
                    DROP COLUMN "ShortDescription",
                    DROP COLUMN "Route_From",
                    DROP COLUMN "Route_To";

                ALTER TABLE "Products" RENAME COLUMN "NameTexts" TO "Name";
                ALTER TABLE "Products" RENAME COLUMN "SeoDescriptionTexts" TO "SeoDescription";
                ALTER TABLE "Products" RENAME COLUMN "ShortDescriptionTexts" TO "ShortDescription";
                ALTER TABLE "Products" RENAME COLUMN "FromTexts" TO "From";
                ALTER TABLE "Products" RENAME COLUMN "ToTexts" TO "To";

                ALTER TABLE "Products"
                    ALTER COLUMN "Name" SET NOT NULL,
                    ALTER COLUMN "SeoDescription" SET NOT NULL,
                    ALTER COLUMN "ShortDescription" SET NOT NULL;

                DROP TABLE "ProductTranslations";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE "ProductTranslations" (
                    "ProductId" uuid NOT NULL,
                    "LanguageId" uuid NOT NULL,
                    "Name" character varying(200) NOT NULL,
                    "SeoDescription" character varying(160) NOT NULL,
                    "ShortDescription" character varying(200) NOT NULL,
                    "Route_From" character varying(200),
                    "Route_To" character varying(200),
                    CONSTRAINT "PK_ProductTranslations" PRIMARY KEY ("ProductId", "LanguageId"),
                    CONSTRAINT "FK_ProductTranslations_Languages_LanguageId" FOREIGN KEY ("LanguageId")
                        REFERENCES "Languages" ("Id") ON DELETE RESTRICT,
                    CONSTRAINT "FK_ProductTranslations_Products_ProductId" FOREIGN KEY ("ProductId")
                        REFERENCES "Products" ("Id") ON DELETE CASCADE);

                CREATE INDEX "IX_ProductTranslations_LanguageId" ON "ProductTranslations" ("LanguageId");

                INSERT INTO "ProductTranslations"
                    ("ProductId", "LanguageId", "Name", "SeoDescription", "ShortDescription", "Route_From", "Route_To")
                SELECT
                    p."Id",
                    l."Id",
                    p."Name" -> l."Id"::text,
                    COALESCE(p."SeoDescription" -> l."Id"::text, ''),
                    COALESCE(p."ShortDescription" -> l."Id"::text, ''),
                    p."From" -> l."Id"::text,
                    p."To" -> l."Id"::text
                FROM "Products" AS p
                JOIN "Languages" AS l ON NOT l."IsDefault" AND p."Name" ? l."Id"::text;

                ALTER TABLE "Products"
                    ADD "NameText" character varying(200),
                    ADD "SeoDescriptionText" character varying(160),
                    ADD "ShortDescriptionText" character varying(200),
                    ADD "Route_From" character varying(200),
                    ADD "Route_To" character varying(200);

                UPDATE "Products" AS p SET
                    "NameText" = COALESCE(p."Name" -> d."Id"::text, ''),
                    "SeoDescriptionText" = COALESCE(p."SeoDescription" -> d."Id"::text, ''),
                    "ShortDescriptionText" = COALESCE(p."ShortDescription" -> d."Id"::text, ''),
                    "Route_From" = p."From" -> d."Id"::text,
                    "Route_To" = p."To" -> d."Id"::text
                FROM (SELECT "Id" FROM "Languages" WHERE "IsDefault") AS d;

                ALTER TABLE "Products"
                    DROP COLUMN "Name",
                    DROP COLUMN "SeoDescription",
                    DROP COLUMN "ShortDescription",
                    DROP COLUMN "From",
                    DROP COLUMN "To";

                ALTER TABLE "Products" RENAME COLUMN "NameText" TO "Name";
                ALTER TABLE "Products" RENAME COLUMN "SeoDescriptionText" TO "SeoDescription";
                ALTER TABLE "Products" RENAME COLUMN "ShortDescriptionText" TO "ShortDescription";

                ALTER TABLE "Products"
                    ALTER COLUMN "Name" SET NOT NULL,
                    ALTER COLUMN "SeoDescription" SET NOT NULL,
                    ALTER COLUMN "ShortDescription" SET NOT NULL;
                """);

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:hstore", ",,");
        }
    }
}
