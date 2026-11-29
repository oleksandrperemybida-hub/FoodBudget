using FoodBudget.Core.Entities;

namespace FoodBudget.Core.Interfaces;

/// <summary>
/// Builds, updates, exports, and transfers shopping list items to Pantry strictly scoped by UserId.
/// </summary>
public interface IShoppingListService
{
    Task<IReadOnlyList<ShoppingListItem>> GetItemsAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ShoppingListItem>> GenerateFromLatestPlanAsync(string userId, CancellationToken cancellationToken = default);
    Task<ShoppingListItem?> TogglePurchasedAsync(string userId, Guid itemId, bool isPurchased, decimal? paidAmount = null, CancellationToken cancellationToken = default);
    Task<int> TransferPurchasedToPantryAsync(string userId, CancellationToken cancellationToken = default);
    string ExportCsv(IEnumerable<ShoppingListItem> items, string culture);
}
