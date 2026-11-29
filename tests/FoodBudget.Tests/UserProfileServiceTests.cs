using FoodBudget.Core.Enums;
using FoodBudget.Core.Models;
using FoodBudget.Infrastructure.Data;
using FoodBudget.Infrastructure.Identity;
using FoodBudget.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FoodBudget.Tests;

public class UserProfileServiceTests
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
        services.AddScoped<UserProfileService>();

        var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        return (connection, provider);
    }

    private static async Task<ApplicationUser> CreateUserAsync(IServiceProvider sp, string email)
    {
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = email, Email = email };
        var result = await userManager.CreateAsync(user, "Pass1234!");
        Assert.True(result.Succeeded);
        return user;
    }

    [Fact]
    public async Task CompleteOnboardingAsync_PersistsAllFields_AndMarksCompleted()
    {
        var (connection, provider) = await CreateTestContextAsync();
        await using var _ = connection;
        await using var __ = provider;
        await using var scope = provider.CreateAsyncScope();

        var user = await CreateUserAsync(scope.ServiceProvider, "alice@foodbudget.local");
        var service = scope.ServiceProvider.GetRequiredService<UserProfileService>();

        var saved = await service.CompleteOnboardingAsync(user.Id, new UserProfileUpdateRequest
        {
            DisplayName = "Alice",
            PreferredCulture = "ru",
            Currency = "eur",
            TimeZoneId = "Europe/Berlin",
            MeasurementSystem = MeasurementSystem.Metric,
            HouseholdSize = 3,
            BudgetAmount = 350.50m,
            BudgetPeriod = BudgetPeriod.Weekly,
            NutritionMode = NutritionMode.Maintenance,
            Age = 29,
            HeightCm = 168m,
            WeightKg = 62.5m,
            ActivityLevel = ActivityLevel.Active,
            BiologicalSex = BiologicalSex.Female,
            Allergens = [Allergen.Peanuts, Allergen.Milk, Allergen.Peanuts],
            IsVegetarian = true,
            FavoriteFoods = "oats, berries",
            FavoriteCuisines = "Mediterranean"
        });

        Assert.True(saved.OnboardingCompleted);
        Assert.Equal("Alice", saved.DisplayName);
        Assert.Equal("ru", saved.PreferredCulture);
        Assert.Equal("EUR", saved.Currency);
        Assert.Equal(3, saved.HouseholdSize);
        Assert.Equal(350.50m, saved.BudgetAmount);
        Assert.Equal(NutritionMode.Maintenance, saved.NutritionMode);
        Assert.Equal(2, saved.Allergens.Count);
        Assert.Contains(Allergen.Peanuts, saved.Allergens);
        Assert.Contains(Allergen.Milk, saved.Allergens);

        var reloaded = await service.GetByUserIdAsync(user.Id);
        Assert.NotNull(reloaded);
        Assert.True(reloaded.OnboardingCompleted);
        Assert.Equal("EUR", reloaded.Currency);
    }

    [Fact]
    public async Task GetByUserIdAsync_AndSaveProfileAsync_IsolateDataBetweenUsers()
    {
        var (connection, provider) = await CreateTestContextAsync();
        await using var _ = connection;
        await using var __ = provider;
        await using var scope = provider.CreateAsyncScope();

        var userA = await CreateUserAsync(scope.ServiceProvider, "usera@foodbudget.local");
        var userB = await CreateUserAsync(scope.ServiceProvider, "userb@foodbudget.local");
        var service = scope.ServiceProvider.GetRequiredService<UserProfileService>();

        await service.CompleteOnboardingAsync(userA.Id, new UserProfileUpdateRequest
        {
            DisplayName = "User A",
            BudgetAmount = 500m,
            Currency = "PLN",
            Allergens = [Allergen.Gluten]
        });

        // User B must not see User A's profile
        var profileB = await service.GetByUserIdAsync(userB.Id);
        Assert.Null(profileB);

        // Updating User B must not affect User A
        await service.SaveProfileAsync(userB.Id, new UserProfileUpdateRequest
        {
            DisplayName = "User B",
            BudgetAmount = 120m,
            Currency = "USD",
            Allergens = [Allergen.Soy]
        });

        var reloadedA = await service.GetByUserIdAsync(userA.Id);
        var reloadedB = await service.GetByUserIdAsync(userB.Id);

        Assert.NotNull(reloadedA);
        Assert.NotNull(reloadedB);
        Assert.Equal("User A", reloadedA.DisplayName);
        Assert.Equal(500m, reloadedA.BudgetAmount);
        Assert.Equal([Allergen.Gluten], reloadedA.Allergens);
        Assert.Equal("User B", reloadedB.DisplayName);
        Assert.Equal(120m, reloadedB.BudgetAmount);
        Assert.Equal([Allergen.Soy], reloadedB.Allergens);
    }

    [Fact]
    public void CountryCurrencyCatalog_HasDefaultCountriesAndCurrencies()
    {
        Assert.Equal(10, CountryCurrencyCatalog.Countries.Count);
        Assert.Equal(6, CountryCurrencyCatalog.Currencies.Count);
        Assert.Equal("PLN", CountryCurrencyCatalog.GetDefaultCurrency("PL"));
        Assert.Equal("UAH", CountryCurrencyCatalog.GetDefaultCurrency("UA"));
        Assert.Equal("EUR", CountryCurrencyCatalog.GetDefaultCurrency("DE"));
        Assert.Equal("CZK", CountryCurrencyCatalog.GetDefaultCurrency("CZ"));
        Assert.Equal("GBP", CountryCurrencyCatalog.GetDefaultCurrency("GB"));
        Assert.Equal("USD", CountryCurrencyCatalog.GetDefaultCurrency("US"));
    }
}
