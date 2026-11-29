using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Revivo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOdometerStreakMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PreviousMileageKm",
                table: "OdometerReadings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "OdometerReadings",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Manual");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OdometerReadings_PreviousMileageKm",
                table: "OdometerReadings",
                sql: "[PreviousMileageKm] IS NULL OR [PreviousMileageKm] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_OdometerReadings_PreviousMileageKm",
                table: "OdometerReadings");

            migrationBuilder.DropColumn(
                name: "PreviousMileageKm",
                table: "OdometerReadings");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "OdometerReadings");
        }
    }
}
