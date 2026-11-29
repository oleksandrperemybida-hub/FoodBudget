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

public class ShelfLifeAndPantryTests
{
    private readonly ShelfLifeService _shelfLife = new();

    [Fact]
    public void Evaluate_UseByVsBestBefore_EnforcesSafetyDifference()
    {
        var today = new DateOnly(2026, 11, 29);

        var expiredUseBy = new PantryItem
        {
            Name = "Raw Chicken",
            Category = ProductCategory.MeatPoultry,
            StorageLocation = StorageLocation.Freezer, // UseBy is NOT extended by freezing
            ExpirationType = ExpirationType.UseBy,
            ExpirationDate = today.AddDays(-1)
        };

        var expiredBestBefore = new PantryItem
        {
            Name = "Dry Pasta",
            Category = ProductCategory.GrainsPasta,
            StorageLocation = StorageLocation.Pantry,
            ExpirationType = ExpirationType.BestBefore,
            ExpirationDate = today.AddDays(-2)
        };

        var evalUseBy = _shelfLife.Evaluate(expiredUseBy, today);
        var evalBestBefore = _shelfLife.Evaluate(expiredBestBefore, today);

        Assert.Equal(ExpirationStatus.Expired, evalUseBy.Status);
        Assert.False(evalUseBy.IsSafeToRecommend);

        Assert.Equal(ExpirationStatus.Expired, evalBestBefore.Status);
        Assert.True(evalBestBefore.IsSafeToRecommend);
        Assert.True(evalBestBefore.IsPastBestBeforeQualityOnly);
    }

    [Fact]
    public void Evaluate_OpenedProductAndUnknownRule_BehaveCorrectly()
    {
        var today = new DateOnly(2026, 11, 29);

        var openedMilk = new PantryItem
        {
            Name = "Milk",
            Category = ProductCategory.Dairy,
            StorageLocation = StorageLocation.Refrigerator,
            ExpirationType = ExpirationType.UseBy,
            ExpirationDate = today.AddDays(10),
            OpenedAt = today.AddDays(-2),
            UseWithinDaysAfterOpening = 3 // Effective expiry = today + 1
        };

        var unverifiedItem = new PantryItem
        {
            Name = "Mystery Jar",
            Category = ProductCategory.Other,
            StorageLocation = StorageLocation.Other,
            PurchaseDate = today.AddDays(-5),
            ExpirationDate = null
        };

        var evalMilk = _shelfLife.Evaluate(openedMilk, today);
        var evalMystery = _shelfLife.Evaluate(unverifiedItem, today);

        Assert.Equal(today.AddDays(1), evalMilk.EffectiveDate);
        Assert.Equal(ExpirationStatus.ExpiringSoon, evalMilk.Status);
        Assert.Equal(1, evalMilk.DaysRemaining);

        Assert.Equal(ExpirationStatus.Unknown, evalMystery.Status);
        Assert.Null(evalMystery.EffectiveDate);
    }

    [Fact]
    public void OrderByFefo_OrdersSoonestExpiringFirst_AndFiltersUnsafeUseBy()
    {
        var today = new DateOnly(2026, 11, 29);

        var items = new[]
        {
            new PantryItem { Name = "Rice", ExpirationType = ExpirationType.BestBefore, ExpirationDate = today.AddDays(30) },
            new PantryItem { Name = "Expired Chicken", ExpirationType = ExpirationType.UseBy, ExpirationDate = today.AddDays(-1) },
            new PantryItem { Name = "Yogurt", ExpirationType = ExpirationType.UseBy, ExpirationDate = today.AddDays(1) },
            new PantryItem { Name = "Unknown", ExpirationType = ExpirationType.EstimatedExpiry, ExpirationDate = null }
        };

        var orderedAll = _shelfLife.OrderByFefo(items, today, safeForRecommendationOnly: false);
        Assert.Equal("Expired Chicken", orderedAll[0].Name);
        Assert.Equal("Yogurt", orderedAll[1].Name);
        Assert.Equal("Rice", orderedAll[2].Name);
        Assert.Equal("Unknown", orderedAll[3].Name);

        var safeOnly = _shelfLife.OrderByFefo(items, today, safeForRecommendationOnly: true);
        Assert.DoesNotContain(safeOnly, i => i.Name == "Expired Chicken");
        Assert.Equal("Yogurt", safeOnly[0].Name);
    }

    [Fact]
    public async Task PantryService_DeductsQuantity_LogsHistory_AndIsolatesUsers()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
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
        services.AddScoped<PantryService>();

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var userA = new ApplicationUser { UserName = "pantryA@fb.local", Email = "pantryA@fb.local" };
        var userB = new ApplicationUser { UserName = "pantryB@fb.local", Email = "pantryB@fb.local" };
        await userManager.CreateAsync(userA, "Pass1234!");
        await userManager.CreateAsync(userB, "Pass1234!");

        var pantry = scope.ServiceProvider.GetRequiredService<PantryService>();
        var added = await pantry.AddItemAsync(userA.Id, new AddPantryItemRequest
        {
            Name = "Greek Yogurt",
            Category = ProductCategory.Dairy,
            Quantity = 400m,
            Unit = "g",
            StorageLocation = StorageLocation.Refrigerator,
            ExpirationType = ExpirationType.UseBy,
            ExpirationDate = new DateOnly(2026, 12, 2)
        });

        await pantry.MarkUsedAsync(userA.Id, added.Id, 150m);

        var itemsA = await pantry.GetItemsAsync(userA.Id);
        var itemsB = await pantry.GetItemsAsync(userB.Id);
        var historyA = await pantry.GetHistoryAsync(userA.Id);
        var historyB = await pantry.GetHistoryAsync(userB.Id);

        Assert.Single(itemsA);
        Assert.Equal(250m, itemsA[0].Quantity);
        Assert.Empty(itemsB);

        Assert.Equal(2, historyA.Count);
        Assert.Contains(historyA, h => h.OperationType == PantryOperationType.Added && h.QuantityDelta == 400m);
        Assert.Contains(historyA, h => h.OperationType == PantryOperationType.Used && h.QuantityDelta == -150m);
        Assert.Empty(historyB);
    }
}
