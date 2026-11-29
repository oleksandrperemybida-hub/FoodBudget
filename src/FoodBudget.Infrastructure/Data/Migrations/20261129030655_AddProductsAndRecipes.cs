using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodBudget.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProductsAndRecipes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: true),
                    NameEn = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                    NameRu = table.Column<string>(type: "TEXT", maxLength: 160, nullable: false),
                    Brand = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    ProductType = table.Column<int>(type: "INTEGER", nullable: false),
                    Category = table.Column<int>(type: "INTEGER", nullable: false),
                    PackageSize = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    Unit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false, defaultValue: "g"),
                    BaseServings = table.Column<int>(type: "INTEGER", nullable: true),
                    CaloriesPer100g = table.Column<decimal>(type: "TEXT", precision: 7, scale: 1, nullable: false),
                    ProteinPer100g = table.Column<decimal>(type: "TEXT", precision: 6, scale: 1, nullable: false),
                    FatPer100g = table.Column<decimal>(type: "TEXT", precision: 6, scale: 1, nullable: false),
                    CarbsPer100g = table.Column<decimal>(type: "TEXT", precision: 6, scale: 1, nullable: false),
                    FiberPer100g = table.Column<decimal>(type: "TEXT", precision: 6, scale: 1, nullable: false),
                    IsLabelData = table.Column<bool>(type: "INTEGER", nullable: false),
                    NutritionSource = table.Column<string>(type: "TEXT", maxLength: 160, nullable: true),
                    PackagePrice = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: true),
                    Currency = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    PriceSource = table.Column<string>(type: "TEXT", maxLength: 160, nullable: true),
                    PriceLastUpdated = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Barcode = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    Allergens = table.Column<string>(type: "TEXT", nullable: false),
                    IsVegetarian = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsVegan = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Recipes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: true),
                    NameEn = table.Column<string>(type: "TEXT", maxLength: 180, nullable: false),
                    NameRu = table.Column<string>(type: "TEXT", maxLength: 180, nullable: false),
                    DescriptionEn = table.Column<string>(type: "TEXT", maxLength: 600, nullable: false),
                    DescriptionRu = table.Column<string>(type: "TEXT", maxLength: 600, nullable: false),
                    InstructionsEn = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: false),
                    InstructionsRu = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: false),
                    ImageKey = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false, defaultValue: "recipes"),
                    Category = table.Column<int>(type: "INTEGER", nullable: false),
                    RecipeType = table.Column<int>(type: "INTEGER", nullable: false),
                    CuisineEn = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    CuisineRu = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    CookingTimeMinutes = table.Column<int>(type: "INTEGER", nullable: false),
                    BaseServings = table.Column<int>(type: "INTEGER", nullable: false),
                    Allergens = table.Column<string>(type: "TEXT", nullable: false),
                    IsVegetarian = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsVegan = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recipes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RecipeIngredients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    RecipeId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Grams = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    DisplayQuantity = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    DisplayUnit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeIngredients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecipeIngredients_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecipeIngredients_Recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "Recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Products_UserId",
                table: "Products",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeIngredients_ProductId",
                table: "RecipeIngredients",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeIngredients_RecipeId",
                table: "RecipeIngredients",
                column: "RecipeId");

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_UserId",
                table: "Recipes",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecipeIngredients");

            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "Recipes");
        }
    }
}
