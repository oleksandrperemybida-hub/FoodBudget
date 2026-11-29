using FoodBudget.Core.Enums;

namespace FoodBudget.Core.Entities;

/// <summary>
/// Food item currently stored in a user's pantry, fridge, or freezer.
/// </summary>
public class PantryItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = string.Empty;
    public Guid? ProductId { get; set; }
    public Product? Product { get; set; }

    public string Name { get; set; } = string.Empty;
    public ProductCategory Category { get; set; } = ProductCategory.Other;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "g";

    public DateOnly? PurchaseDate { get; set; }
    public DateOnly? ExpirationDate { get; set; }
    public ExpirationType ExpirationType { get; set; } = ExpirationType.BestBefore;
    public StorageLocation StorageLocation { get; set; } = StorageLocation.Pantry;

    public decimal? Price { get; set; }
    public string? Currency { get; set; }

    public DateOnly? OpenedAt { get; set; }
    public int? UseWithinDaysAfterOpening { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
