using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodBudget.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SimplifyUserPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DislikedFoods",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "FavoriteCuisines",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "FavoriteFoods",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "ForbiddenFoods",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "IsVegan",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "IsVegetarian",
                table: "UserProfiles");

            migrationBuilder.RenameColumn(
                name: "Allergens",
                table: "UserProfiles",
                newName: "FavoriteProducts");

            migrationBuilder.AddColumn<string>(
                name: "ExcludedProducts",
                table: "UserProfiles",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExcludedProducts",
                table: "UserProfiles");

            migrationBuilder.RenameColumn(
                name: "FavoriteProducts",
                table: "UserProfiles",
                newName: "Allergens");

            migrationBuilder.AddColumn<string>(
                name: "DislikedFoods",
                table: "UserProfiles",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FavoriteCuisines",
                table: "UserProfiles",
                type: "TEXT",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FavoriteFoods",
                table: "UserProfiles",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ForbiddenFoods",
                table: "UserProfiles",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsVegan",
                table: "UserProfiles",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsVegetarian",
                table: "UserProfiles",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }
    }
}
