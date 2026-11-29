using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Interfaces;
using FoodBudget.Core.Models;
using FoodBudget.Core.Services;
using FoodBudget.Infrastructure.Data;
using FoodBudget.Infrastructure.Identity;
using FoodBudget.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FoodBudget.Tests;

public class MealPlanningServiceTests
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
    public async Task GeneratePlanAsync_ExcludesAllergens_SupportsFlexibleMode_AndIsolatesUsers()
    {
        var (connection, provider) = await CreateTestContextAsync();
        await using var _ = connection;
        await using var __ = provider;
        await using var scope = provider.CreateAsyncScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var userA = new ApplicationUser { UserName = "mpA@fb.local", Email = "mpA@fb.local" };
        var userB = new ApplicationUser { UserName = "mpB@fb.local", Email = "mpB@fb.local" };
        await userManager.CreateAsync(userA, "Pass1234!");
        await userManager.CreateAsync(userB, "Pass1234!");

        var profileService = scope.ServiceProvider.GetRequiredService<IUserProfileService>();
        await profileService.CompleteOnboardingAsync(userA.Id, new UserProfileUpdateRequest
        {
            NutritionMode = NutritionMode.Flexible,
            HouseholdSize = 2,
            BudgetAmount = 250m,
            Currency = "PLN",
            ExcludedProducts = ["виноград", "молоко"]
        });

        var planner = scope.ServiceProvider.GetRequiredService<IMealPlanningService>();
        var result = await planner.GeneratePlanAsync(userA.Id, new MealPlanGenerateRequest
        {
            DaysCount = 7,
            MealsPerDay = 3
        });

        Assert.True(result.Success);
        Assert.NotNull(result.Plan);
        Assert.Equal(21, result.Plan.Entries.Count);

        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var recipeIds = result.Plan.Entries.Where(e => e.RecipeId.HasValue).Select(e => e.RecipeId!.Value).Distinct().ToList();
        var usedRecipes = await db.Recipes
            .Include(r => r.Ingredients)
            .ThenInclude(i => i.Product)
            .Where(r => recipeIds.Contains(r.Id))
            .ToListAsync();
        Assert.DoesNotContain(usedRecipes, r => IngredientMatcher.RecipeMatchesAnyTerm(r, ["виноград", "молоко"]));
        Assert.True(recipeIds.Count >= 10, $"Expected high variety across 7-day plan, got {recipeIds.Count} distinct recipes.");

        // User B must not see User A's plan
        var planForB = await planner.GetLatestPlanAsync(userB.Id);
        Assert.Null(planForB);
    }

    [Fact]
    public async Task ReplanForRemainingBudgetAsync_UpdatesBudget_AndReturnsFailureWhenNoRecipesMatch()
    {
        var (connection, provider) = await CreateTestContextAsync();
        await using var _ = connection;
        await using var __ = provider;
        await using var scope = provider.CreateAsyncScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = "mpC@fb.local", Email = "mpC@fb.local" };
        await userManager.CreateAsync(user, "Pass1234!");

        var planner = scope.ServiceProvider.GetRequiredService<IMealPlanningService>();
        var generated = await planner.GeneratePlanAsync(user.Id, new MealPlanGenerateRequest { DaysCount = 3, MealsPerDay = 2 });
        Assert.True(generated.Success);
        Assert.NotNull(generated.Plan);

        var replanned = await planner.ReplanForRemainingBudgetAsync(user.Id, generated.Plan.Id, remainingBudget: 40m, remainingDays: 2);
        Assert.True(replanned.Success);
        Assert.Equal(40m, replanned.Plan!.BudgetLimit);

        // Impossible time constraint -> honest failure
        var impossible = await planner.GeneratePlanAsync(user.Id, new MealPlanGenerateRequest { MaxCookingTimeMinutes = 1 });
        Assert.False(impossible.Success);
        Assert.Equal("Planner_NoMatchingRecipes", impossible.FailureReasonKey);
    }
}
