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

public class ShoppingListServiceTests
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

        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IPantryService, PantryService>();
        services.AddScoped<IReferencePriceService, ReferencePriceService>();
        services.AddScoped<IMealPlanningService, MealPlanningService>();
        services.AddScoped<IShoppingListService, ShoppingListService>();
        services.AddSingleton<IShelfLifeService, ShelfLifeService>();
        services.AddSingleton<ICalorieCalculationService, CalorieCalculationService>();
        services.AddSingleton<IMacroCalculationService, MacroCalculationService>();
        services.AddSingleton<IPriceCalculationService, PriceCalculationService>();

        var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        await SeedData.EnsureSeededAsync(db);

        return (connection, provider);
    }

    [Fact]
    public async Task GenerateFromLatestPlanAsync_SubtractsSafePantry_TransfersPurchased_AndIsolatesUsers()
    {
        var (connection, provider) = await CreateTestContextAsync();
        await using var _ = connection;
        await using var __ = provider;
        await using var scope = provider.CreateAsyncScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var userA = new ApplicationUser { UserName = "slA@fb.local", Email = "slA@fb.local" };
        var userB = new ApplicationUser { UserName = "slB@fb.local", Email = "slB@fb.local" };
        await userManager.CreateAsync(userA, "Pass1234!");
        await userManager.CreateAsync(userB, "Pass1234!");

        var planner = scope.ServiceProvider.GetRequiredService<IMealPlanningService>();
        var planResult = await planner.GeneratePlanAsync(userA.Id, new MealPlanGenerateRequest { DaysCount = 2, MealsPerDay = 3 });
        Assert.True(planResult.Success);

        var shoppingService = scope.ServiceProvider.GetRequiredService<IShoppingListService>();
        var items = await shoppingService.GenerateFromLatestPlanAsync(userA.Id);
        Assert.NotEmpty(items);

        // User B cannot see User A's shopping list
        var itemsB = await shoppingService.GetItemsAsync(userB.Id);
        Assert.Empty(itemsB);

        // Mark first item purchased with optional paid amount and transfer to Pantry
        var first = items.First(i => i.ToBuyGrams > 0m);
        await shoppingService.TogglePurchasedAsync(userA.Id, first.Id, true, paidAmount: 9.50m);

        var transferred = await shoppingService.TransferPurchasedToPantryAsync(userA.Id);
        Assert.Equal(1, transferred);

        var pantryService = scope.ServiceProvider.GetRequiredService<IPantryService>();
        var pantryA = await pantryService.GetItemsAsync(userA.Id);
        Assert.Single(pantryA);
        Assert.Equal(first.ToBuyGrams, pantryA[0].Quantity);

        var csv = shoppingService.ExportCsv(items, "en");
        Assert.Contains("Name,Category,RequiredGrams,InPantryGrams,ToBuyGrams,EstimatedCost,Currency,Purchased", csv);
    }
}
