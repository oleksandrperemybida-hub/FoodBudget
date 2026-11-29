using FoodBudget.Core.Interfaces;
using FoodBudget.Infrastructure.Data;
using FoodBudget.Infrastructure.Identity;
using FoodBudget.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FoodBudget.Infrastructure;

/// <summary>
/// Dependency injection registration for FoodBudget infrastructure services and SQLite persistence.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite(connectionString, sql =>
                sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        services.AddSingleton<FileLoggingEmailSender>();
        services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<FileLoggingEmailSender>());
        services.AddSingleton<Microsoft.AspNetCore.Identity.IEmailSender<ApplicationUser>>(sp => sp.GetRequiredService<FileLoggingEmailSender>());
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IReferencePriceService, ReferencePriceService>();
        services.AddScoped<IPantryService, PantryService>();
        services.AddScoped<IMealPlanningService, MealPlanningService>();
        services.AddScoped<IShoppingListService, ShoppingListService>();
        services.AddScoped<IUserDataCleanupService, UserDataCleanupService>();
        services.AddSingleton<IAiProvider, NotImplementedAiProvider>();
        services.AddSingleton<ICalorieCalculationService, FoodBudget.Core.Services.CalorieCalculationService>();
        services.AddSingleton<IMacroCalculationService, FoodBudget.Core.Services.MacroCalculationService>();
        services.AddSingleton<IPriceCalculationService, FoodBudget.Core.Services.PriceCalculationService>();
        services.AddSingleton<IShelfLifeService, FoodBudget.Core.Services.ShelfLifeService>();

        return services;
    }
}
