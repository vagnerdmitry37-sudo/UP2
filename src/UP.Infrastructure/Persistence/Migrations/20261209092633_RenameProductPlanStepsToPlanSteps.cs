using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameProductPlanStepsToPlanSteps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            Rename(migrationBuilder, from: "ProductPlanSteps", to: "PlanSteps", fromType: "ProductPlanStep", toType: "PlanStep");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            Rename(migrationBuilder, from: "PlanSteps", to: "ProductPlanSteps", fromType: "PlanStep", toType: "ProductPlanStep");

        private static void Rename(MigrationBuilder migrationBuilder, string from, string to, string fromType, string toType)
        {
            migrationBuilder.DropForeignKey(name: $"FK_{from}_Products_ProductId", table: from);
            migrationBuilder.DropPrimaryKey(name: $"PK_{from}", table: from);
            migrationBuilder.RenameTable(name: from, newName: to);
            migrationBuilder.RenameIndex(name: $"IX_{from}_ProductId", table: to, newName: $"IX_{to}_ProductId");
            migrationBuilder.AddPrimaryKey(name: $"PK_{to}", table: to, column: "Id");
            migrationBuilder.AddForeignKey(
                name: $"FK_{to}_Products_ProductId",
                table: to,
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
            migrationBuilder.Sql($"UPDATE \"HistoryRecords\" SET \"EntityType\" = '{toType}' WHERE \"EntityType\" = '{fromType}';");
        }
    }
}
