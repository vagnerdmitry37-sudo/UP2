using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StoreProductPlanStepIconAsName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "ProductPlanSteps" SET "Icon" = CASE "Icon"
                    WHEN 'Point' THEN 'circle'
                    WHEN 'Meeting' THEN 'users'
                    WHEN 'Flight' THEN 'send'
                    WHEN 'Car' THEN 'car'
                    WHEN 'Assistance' THEN 'briefcase'
                    WHEN 'Hotel' THEN 'building'
                    WHEN 'Clock' THEN 'clock'
                    WHEN 'Location' THEN 'map-marker'
                    WHEN 'Ticket' THEN 'ticket'
                    WHEN 'Camera' THEN 'camera'
                    WHEN 'Food' THEN 'shop'
                    WHEN 'Walk' THEN 'compass'
                    ELSE "Icon"
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "ProductPlanSteps" SET "Icon" = CASE "Icon"
                    WHEN 'circle' THEN 'Point'
                    WHEN 'users' THEN 'Meeting'
                    WHEN 'send' THEN 'Flight'
                    WHEN 'car' THEN 'Car'
                    WHEN 'briefcase' THEN 'Assistance'
                    WHEN 'building' THEN 'Hotel'
                    WHEN 'clock' THEN 'Clock'
                    WHEN 'map-marker' THEN 'Location'
                    WHEN 'ticket' THEN 'Ticket'
                    WHEN 'camera' THEN 'Camera'
                    WHEN 'shop' THEN 'Food'
                    WHEN 'compass' THEN 'Walk'
                    ELSE "Icon"
                END;
                """);
        }
    }
}
