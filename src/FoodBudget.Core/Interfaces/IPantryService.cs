using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;

namespace FoodBudget.Core.Interfaces;

public sealed class AddPantryItemRequest
{
    public Guid? ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public ProductCategory Category { get; set; } = ProductCategory.Other;
    public decimal Quantity { get; set; } = 100m;
    public string Unit { get; set; } = "g";
    public DateOnly? PurchaseDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public DateOnly? ExpirationDate { get; set; }
    public ExpirationType ExpirationType { get; set; } = ExpirationType.BestBefore;
    public StorageLocation StorageLocation { get; set; } = StorageLocation.Pantry;
    public decimal? Price { get; set; }
    public string? Currency { get; set; }
    public int? UseWithinDaysAfterOpening { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// Manages user's home pantry inventory and operation history strictly scoped by UserId.
/// </summary>
public interface IPantryService
{
    Task<IReadOnlyList<PantryItem>> GetItemsAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PantryTransaction>> GetHistoryAsync(string userId, int take = 50, CancellationToken cancellationToken = default);
    Task<PantryItem> AddItemAsync(string userId, AddPantryItemRequest request, CancellationToken cancellationToken = default);
    Task<PantryItem?> UpdateQuantityAsync(string userId, Guid itemId, decimal newQuantity, CancellationToken cancellationToken = default);
    Task<PantryItem?> MarkUsedAsync(string userId, Guid itemId, decimal usedQuantity, CancellationToken cancellationToken = default);
    Task<PantryItem?> MarkOpenedAsync(string userId, Guid itemId, DateOnly openedDate, int? useWithinDays = null, CancellationToken cancellationToken = default);
    Task<PantryItem?> MoveLocationAsync(string userId, Guid itemId, StorageLocation newLocation, CancellationToken cancellationToken = default);
    Task<bool> DeleteItemAsync(string userId, Guid itemId, CancellationToken cancellationToken = default);
}
