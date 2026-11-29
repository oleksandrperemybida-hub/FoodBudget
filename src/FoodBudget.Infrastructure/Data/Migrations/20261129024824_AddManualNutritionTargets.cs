using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodBudget.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddManualNutritionTargets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ManualCalorieTarget",
                table: "UserProfiles",
                type: "TEXT",
                precision: 7,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ManualCarbsG",
                table: "UserProfiles",
                type: "TEXT",
                precision: 6,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ManualFatG",
                table: "UserProfiles",
                type: "TEXT",
                precision: 6,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ManualFiberG",
                table: "UserProfiles",
                type: "TEXT",
                precision: 6,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ManualProteinG",
                table: "UserProfiles",
                type: "TEXT",
                precision: 6,
                scale: 1,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ManualCalorieTarget",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "ManualCarbsG",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "ManualFatG",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "ManualFiberG",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "ManualProteinG",
                table: "UserProfiles");
        }
    }
}
