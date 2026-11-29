using FoodBudget.Core.Interfaces;
using FoodBudget.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FoodBudget.Infrastructure.Services;

/// <summary>
/// Deletes all personal domain records for a user while preserving global seed data and other users' data.
/// </summary>
public class UserDataCleanupService(ApplicationDbContext dbContext) : IUserDataCleanupService
{
    public async Task DeleteAllUserDataAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var shopping = await dbContext.ShoppingListItems.Where(x => x.UserId == userId).ToListAsync(cancellationToken);
        dbContext.ShoppingListItems.RemoveRange(shopping);

        var plans = await dbContext.MealPlans.Include(p => p.Entries).Where(x => x.UserId == userId).ToListAsync(cancellationToken);
        dbContext.MealPlans.RemoveRange(plans);

        var txs = await dbContext.PantryTransactions.Where(x => x.UserId == userId).ToListAsync(cancellationToken);
        dbContext.PantryTransactions.RemoveRange(txs);

        var pantry = await dbContext.PantryItems.Where(x => x.UserId == userId).ToListAsync(cancellationToken);
        dbContext.PantryItems.RemoveRange(pantry);

        var customRecipes = await dbContext.Recipes.Include(r => r.Ingredients).Where(x => x.UserId == userId).ToListAsync(cancellationToken);
        dbContext.Recipes.RemoveRange(customRecipes);

        var customProducts = await dbContext.Products.Where(x => x.UserId == userId).ToListAsync(cancellationToken);
        dbContext.Products.RemoveRange(customProducts);

        var profiles = await dbContext.UserProfiles.Where(x => x.UserId == userId).ToListAsync(cancellationToken);
        dbContext.UserProfiles.RemoveRange(profiles);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
