using FoodBudget.Infrastructure.Data;
using FoodBudget.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FoodBudget.Tests;

public class ApplicationDbContextTests
{
    [Fact]
    public async Task Migrations_CreateSchemaAndPersistApplicationUser_ViaIdentityUserManager()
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

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            UserName = "chef@foodbudget.local",
            Email = "chef@foodbudget.local",
            DisplayName = "Chef",
            PreferredCulture = "ru",
            PreferredTheme = "dark"
        };

        var result = await userManager.CreateAsync(user, "Pass1234!");
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Description)));

        var saved = await userManager.FindByEmailAsync("chef@foodbudget.local");
        Assert.NotNull(saved);
        Assert.Equal("Chef", saved.DisplayName);
        Assert.Equal("ru", saved.PreferredCulture);
        Assert.Equal("dark", saved.PreferredTheme);
    }
}
