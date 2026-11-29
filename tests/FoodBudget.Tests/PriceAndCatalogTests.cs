using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Exceptions;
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

        var grapeFree = await catalog.GetRecipesAsync(
            userId: null,
            excludedTerms: ["виноград"]);

        Assert.True(grapeFree.Count < allRecipes.Count, "Expected at least one seeded recipe with grapes to be excluded.");
        Assert.DoesNotContain(grapeFree, r => IngredientMatcher.RecipeMatchesAnyTerm(r, ["виноград"]));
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

    [Fact]
    public void PriceCalculationService_RespectsPriority_CalibrationFactor_AndCurrencyIsolation()
    {
        var sut = new PriceCalculationService();

        var userPricedProduct = new Product
        {
            Id = Guid.NewGuid(),
            NameEn = "Oats",
            Category = ProductCategory.GrainsPasta,
            PackageSize = 500m,
            Unit = "g",
            PackagePrice = 5.00m,
            Currency = "PLN",
            PriceSource = "User purchase",
            PriceLastUpdated = new DateOnly(2026, 11, 29)
        };

        var refOnlyProduct = new Product
        {
            Id = Guid.NewGuid(),
            NameEn = "Chicken breast",
            Category = ProductCategory.MeatPoultry,
            PackageSize = 500m,
            Unit = "g",
            PackagePrice = null
        };

        var unknownProduct = new Product
        {
            Id = Guid.NewGuid(),
            NameEn = "Exotic spice",
            Category = ProductCategory.Other,
            PackageSize = 100m,
            Unit = "g",
            PackagePrice = null
        };

        var refs = new List<ReferencePrice>
        {
            // Should be ignored for userPricedProduct (UserEntered wins)
            new()
            {
                ProductId = userPricedProduct.Id,
                Country = "PL",
                Currency = "PLN",
                PricePerUnit = 20.00m,
                Unit = "kg",
                UnitGrams = 1000m,
                SourceName = "GUS DBW",
                DataDate = new DateOnly(2026, 10, 1)
            },
            // Should be used for refOnlyProduct * 1.20 calibration factor
            new()
            {
                ProductId = refOnlyProduct.Id,
                Country = "PL",
                Currency = "PLN",
                PricePerUnit = 25.00m,
                Unit = "kg",
                UnitGrams = 1000m,
                SourceName = "GUS DBW",
                DataDate = new DateOnly(2026, 10, 1)
            },
            // EUR price must NOT be used when user currency is PLN
            new()
            {
                ProductId = unknownProduct.Id,
                Country = "PL",
                Currency = "EUR",
                PricePerUnit = 10.00m,
                Unit = "kg",
                UnitGrams = 1000m,
                SourceName = "GUS DBW",
                DataDate = new DateOnly(2026, 10, 1)
            }
        };

        var r1 = sut.ResolveIngredientCost(userPricedProduct, 100m, "PL", "PLN", 1.20m, refs);
        Assert.Equal(PriceSourceKind.UserEntered, r1.SourceKind);
        Assert.False(r1.IsApproximate);
        Assert.Equal(1.00m, r1.Cost);

        var r2 = sut.ResolveIngredientCost(refOnlyProduct, 200m, "PL", "PLN", 1.20m, refs);
        Assert.Equal(PriceSourceKind.ReferenceCalibrated, r2.SourceKind);
        Assert.True(r2.IsApproximate);
        Assert.Equal(6.00m, r2.Cost); // 25 * (200/1000) * 1.20 = 6.00
        Assert.Equal("GUS DBW", r2.SourceName);

        var r3 = sut.ResolveIngredientCost(unknownProduct, 100m, "PL", "PLN", 1.20m, refs);
        Assert.Equal(PriceSourceKind.Unknown, r3.SourceKind);
        Assert.Null(r3.Cost);

        var recipe = new Recipe
        {
            BaseServings = 1,
            Ingredients =
            [
                new RecipeIngredient { Product = userPricedProduct, Grams = 100m },
                new RecipeIngredient { Product = refOnlyProduct, Grams = 200m },
                new RecipeIngredient { Product = unknownProduct, Grams = 100m }
            ]
        };

        var recipeCost = sut.CalculateRecipeCost(recipe, 1, "PL", "PLN", 1.20m, refs);
        Assert.Equal(2, recipeCost.KnownPriceIngredientsCount);
        Assert.Equal(3, recipeCost.TotalIngredientsCount);
        Assert.True(recipeCost.HasUnknownPrices);
        Assert.True(recipeCost.IsApproximate);
        Assert.Equal(7.00m, recipeCost.TotalCost);
    }

    [Fact]
    public async Task ReferencePriceService_ImportsCsv_AndIsolatesUserPurchases()
    {
        var (connection, provider) = await CreateTestContextAsync();
        await using var _ = connection;
        await using var __ = provider;
        await using var scope = provider.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var userA = new ApplicationUser { UserName = "pa@fb.local", Email = "pa@fb.local" };
        var userB = new ApplicationUser { UserName = "pb@fb.local", Email = "pb@fb.local" };
        await userManager.CreateAsync(userA, "Pass1234!");
        await userManager.CreateAsync(userB, "Pass1234!");

        var refService = new ReferencePriceService(db);
        var csv = """
            ItemName;ProductCategory;Country;Currency;PricePerUnit;Unit;UnitGrams;SourceName;SourceUrl;DataDate
            Rolled oats;GrainsPasta;PL;PLN;8.50;kg;1000;GUS DBW;https://dbw.stat.gov.pl;2026-10-01
            UnknownUnmatchedItem;InvalidCat;PL;PLN;12.00;kg;1000;GUS DBW;https://dbw.stat.gov.pl;2026-10-01
            """;

        await using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(csv));
        var importResult = await refService.ImportFromCsvAsync(ms, "PL");

        Assert.Equal(1, importResult.ImportedCount);
        Assert.Equal(1, importResult.UnmatchedCount);

        var oats = await db.Products.FirstAsync(p => p.NameEn == "Rolled oats" && p.UserId == null);
        Assert.Null(oats.PackagePrice); // Seed product has no fabricated price

        await refService.RecordUserPurchaseAsync(userA.Id, oats.Id, 6.40m, "PLN");

        var userAProducts = await db.Products.Where(p => p.UserId == userA.Id).ToListAsync();
        var userBProducts = await db.Products.Where(p => p.UserId == userB.Id).ToListAsync();
        Assert.Single(userAProducts);
        Assert.Equal(6.40m, userAProducts[0].PackagePrice);
        Assert.Empty(userBProducts);
    }

    [Fact]
    public async Task UserScopedServices_ThrowUserNotFoundException_WhenUserDoesNotExist()
    {
        var (connection, provider) = await CreateTestContextAsync();
        await using var _ = connection;
        await using var __ = provider;
        await using var scope = provider.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogService>();
        var pantry = new PantryService(db);
        var refPrices = new ReferencePriceService(db);
        var oats = await db.Products.FirstAsync(p => p.NameEn == "Rolled oats" && p.UserId == null);
        const string missingUserId = "stale-cookie-user-id";

        await Assert.ThrowsAsync<UserNotFoundException>(() =>
            catalog.CreateCustomProductAsync(missingUserId, new CreateProductRequest { NameEn = "Test", NameRu = "Тест" }));

        await Assert.ThrowsAsync<UserNotFoundException>(() =>
            pantry.AddItemAsync(missingUserId, new AddPantryItemRequest { Name = "Milk", Quantity = 1m }));

        await Assert.ThrowsAsync<UserNotFoundException>(() =>
            refPrices.RecordUserPurchaseAsync(missingUserId, oats.Id, 5.00m, "PLN"));

        Assert.Empty(await db.PantryItems.Where(p => p.UserId == missingUserId).ToListAsync());
        Assert.Empty(await db.Products.Where(p => p.UserId == missingUserId).ToListAsync());
    }
}
