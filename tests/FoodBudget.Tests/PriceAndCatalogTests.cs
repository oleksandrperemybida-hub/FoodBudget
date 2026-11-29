using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Interfaces;
using FoodBudget.Core.Services;
using FoodBudget.Infrastructure.Data;
using FoodBudget.Infrastructure.Identity;
using FoodBudget.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FoodBudget.Tests;

public class PriceAndCatalogTests
{
    private static async Task<(SqliteConnection Connection, ServiceProvider Provider)> CreateTestContextAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.AddScoped<CatalogService>();

        var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        await SeedData.EnsureSeededAsync(db);

        return (connection, provider);
    }

    [Fact]
    public void PriceCalculationService_ComputesCost_AndReturnsUnknownWhenMissingPrice()
    {
        var sut = new PriceCalculationService();

        var rice = new Product
        {
            NameEn = "Rice",
            PackageSize = 1000m,
            Unit = "g",
            PackagePrice = 8.00m,
            Currency = "PLN"
        };

        var unknownBurger = new Product
        {
            NameEn = "Burger",
            PackageSize = 220m,
            Unit = "g",
            PackagePrice = null
        };

        Assert.Equal(2.00m, sut.CalculateIngredientCost(rice, 250m));
        Assert.Null(sut.CalculateIngredientCost(unknownBurger, 220m));

        var recipeWithUnknown = new Recipe
        {
            BaseServings = 1,
            Ingredients = [new RecipeIngredient { Product = unknownBurger, Grams = 220m }]
        };
        var costResult = sut.CalculateRecipeCost(recipeWithUnknown, 1);
        Assert.True(costResult.HasUnknownPrices);
        Assert.Null(costResult.TotalCost);
    }

    [Fact]
    public async Task SeedData_HasAtLeast30BilingualRecipes_AndExcludesAllergens()
    {
        var (connection, provider) = await CreateTestContextAsync();
        await using var _ = connection;
        await using var __ = provider;
        await using var scope = provider.CreateAsyncScope();

        var catalog = scope.ServiceProvider.GetRequiredService<CatalogService>();
        var allRecipes = await catalog.GetRecipesAsync(userId: null);

        Assert.True(allRecipes.Count >= 30, $"Expected >= 30 seeded recipes, found {allRecipes.Count}");
        Assert.All(allRecipes, r =>
        {
            Assert.False(string.IsNullOrWhiteSpace(r.NameEn));
            Assert.False(string.IsNullOrWhiteSpace(r.NameRu));
            Assert.NotEmpty(r.Ingredients);
        });

        var peanutFree = await catalog.GetRecipesAsync(
            userId: null,
            excludedAllergens: [Allergen.Peanuts]);

        Assert.DoesNotContain(peanutFree, r => r.Allergens.Contains(Allergen.Peanuts));
    }

    [Fact]
    public async Task CatalogService_IsolatesCustomProductsAndRecipesByUserId()
    {
        var (connection, provider) = await CreateTestContextAsync();
        await using var _ = connection;
        await using var __ = provider;
        await using var scope = provider.CreateAsyncScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var userA = new ApplicationUser { UserName = "a@fb.local", Email = "a@fb.local" };
        var userB = new ApplicationUser { UserName = "b@fb.local", Email = "b@fb.local" };
        await userManager.CreateAsync(userA, "Pass1234!");
        await userManager.CreateAsync(userB, "Pass1234!");

        var catalog = scope.ServiceProvider.GetRequiredService<CatalogService>();
        var customProduct = await catalog.CreateCustomProductAsync(userA.Id, new CreateProductRequest
        {
            NameEn = "Secret A Granola",
            NameRu = "Секретная гранола A",
            PackageSize = 300m,
            CaloriesPer100g = 420m
        });

        var customRecipe = await catalog.CreateCustomRecipeAsync(userA.Id, new CreateRecipeRequest
        {
            NameEn = "Secret A Bowl",
            NameRu = "Секретный боул A",
            Ingredients = [(customProduct.Id, 100m)]
        });

        var productsForB = await catalog.GetProductsAsync(userB.Id);
        Assert.DoesNotContain(productsForB, p => p.Id == customProduct.Id);

        var recipeForB = await catalog.GetRecipeByIdAsync(customRecipe.Id, userB.Id);
        Assert.Null(recipeForB);
    }
}
