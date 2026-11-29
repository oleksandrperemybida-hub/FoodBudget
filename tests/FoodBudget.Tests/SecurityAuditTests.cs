using System.Reflection;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Interfaces;
using FoodBudget.Core.Models;
using FoodBudget.Core.Services;
using FoodBudget.Infrastructure.Data;
using FoodBudget.Infrastructure.Identity;
using FoodBudget.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FoodBudget.Tests;

public class SecurityAuditTests
{
    [Fact]
    public void AllProtectedAppPages_RequireAuthorizeAttribute()
    {
        var webAssembly = typeof(FoodBudget.Web.SharedResource).Assembly;
        var publicRoutes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "/",
            "/Error",
            "/not-found"
        };

        var pageTypes = webAssembly.GetTypes()
            .Where(t => t.Namespace == "FoodBudget.Web.Components.Pages"
                     && t.GetCustomAttributes<RouteAttribute>().Any());

        foreach (var page in pageTypes)
        {
            var route = page.GetCustomAttribute<RouteAttribute>()!.Template;
            if (publicRoutes.Contains(route))
            {
                continue;
            }

            var hasAuthorize = page.GetCustomAttributes<AuthorizeAttribute>().Any();
            Assert.True(hasAuthorize, $"Page '{page.Name}' (route '{route}') is missing [Authorize].");
        }
    }

    [Fact]
    public async Task DeleteAllUserDataAsync_RemovesAllUserData_WithoutAffectingOtherUsersOrSeed()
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

        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IPantryService, PantryService>();
        services.AddScoped<IReferencePriceService, ReferencePriceService>();
        services.AddScoped<IMealPlanningService, MealPlanningService>();
        services.AddScoped<IShoppingListService, ShoppingListService>();
        services.AddScoped<IUserDataCleanupService, UserDataCleanupService>();
        services.AddSingleton<IShelfLifeService, ShelfLifeService>();
        services.AddSingleton<ICalorieCalculationService, CalorieCalculationService>();
        services.AddSingleton<IMacroCalculationService, MacroCalculationService>();
        services.AddSingleton<IPriceCalculationService, PriceCalculationService>();

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        await SeedData.EnsureSeededAsync(db);

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var userA = new ApplicationUser { UserName = "delA@fb.local", Email = "delA@fb.local" };
        var userB = new ApplicationUser { UserName = "delB@fb.local", Email = "delB@fb.local" };
        await userManager.CreateAsync(userA, "Pass1234!");
        await userManager.CreateAsync(userB, "Pass1234!");

        var profileService = scope.ServiceProvider.GetRequiredService<IUserProfileService>();
        var pantryService = scope.ServiceProvider.GetRequiredService<IPantryService>();
        var planner = scope.ServiceProvider.GetRequiredService<IMealPlanningService>();
        var shopping = scope.ServiceProvider.GetRequiredService<IShoppingListService>();
        var catalog = scope.ServiceProvider.GetRequiredService<ICatalogService>();
        var cleanup = scope.ServiceProvider.GetRequiredService<IUserDataCleanupService>();

        await profileService.CompleteOnboardingAsync(userA.Id, new UserProfileUpdateRequest { DisplayName = "A" });
        await profileService.CompleteOnboardingAsync(userB.Id, new UserProfileUpdateRequest { DisplayName = "B" });
        await pantryService.AddItemAsync(userA.Id, new AddPantryItemRequest { Name = "Milk A", Quantity = 500m });
        await pantryService.AddItemAsync(userB.Id, new AddPantryItemRequest { Name = "Milk B", Quantity = 500m });
        await catalog.CreateCustomProductAsync(userA.Id, new CreateProductRequest { NameEn = "Custom A", NameRu = "A" });
        await planner.GeneratePlanAsync(userA.Id, new MealPlanGenerateRequest { DaysCount = 1, MealsPerDay = 2 });
        await shopping.GenerateFromLatestPlanAsync(userA.Id);

        await cleanup.DeleteAllUserDataAsync(userA.Id);

        Assert.Empty(await db.UserProfiles.Where(x => x.UserId == userA.Id).ToListAsync());
        Assert.Empty(await db.PantryItems.Where(x => x.UserId == userA.Id).ToListAsync());
        Assert.Empty(await db.PantryTransactions.Where(x => x.UserId == userA.Id).ToListAsync());
        Assert.Empty(await db.MealPlans.Where(x => x.UserId == userA.Id).ToListAsync());
        Assert.Empty(await db.ShoppingListItems.Where(x => x.UserId == userA.Id).ToListAsync());
        Assert.Empty(await db.Products.Where(x => x.UserId == userA.Id).ToListAsync());

        // User B and global seed data remain intact
        Assert.Single(await db.UserProfiles.Where(x => x.UserId == userB.Id).ToListAsync());
        Assert.Single(await db.PantryItems.Where(x => x.UserId == userB.Id).ToListAsync());
        Assert.True(await db.Recipes.CountAsync(r => r.UserId == null) >= 30);
    }
}
