using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodBudget.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReferencePricesAndCalibration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "UserProfiles",
                type: "TEXT",
                maxLength: 10,
                nullable: false,
                defaultValue: "PL");

            migrationBuilder.AddColumn<decimal>(
                name: "PriceCalibrationFactor",
                table: "UserProfiles",
                type: "TEXT",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 1.00m);

            migrationBuilder.AddColumn<decimal>(
                name: "WeeklyFoodSpendEstimate",
                table: "UserProfiles",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReferencePrices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Category = table.Column<int>(type: "INTEGER", nullable: true),
                    ItemName = table.Column<string>(type: "TEXT", maxLength: 180, nullable: false),
                    Country = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Currency = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    PricePerUnit = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    Unit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    UnitGrams = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    SourceName = table.Column<string>(type: "TEXT", maxLength: 180, nullable: false),
                    SourceUrl = table.Column<string>(type: "TEXT", maxLength: 400, nullable: true),
                    DataDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    ImportedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferencePrices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReferencePrices_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReferencePrices_Country_Currency",
                table: "ReferencePrices",
                columns: new[] { "Country", "Currency" });

            migrationBuilder.CreateIndex(
                name: "IX_ReferencePrices_ProductId",
                table: "ReferencePrices",
                column: "ProductId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReferencePrices");

            migrationBuilder.DropColumn(
                name: "Country",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "PriceCalibrationFactor",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "WeeklyFoodSpendEstimate",
                table: "UserProfiles");
        }
    }
}
