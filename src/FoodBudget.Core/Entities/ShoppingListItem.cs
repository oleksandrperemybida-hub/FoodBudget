using FoodBudget.Core.Enums;

namespace FoodBudget.Core.Entities;

/// <summary>
/// Aggregated shopping list item derived from a user's meal plan minus safe pantry stock.
/// </summary>
public class ShoppingListItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = string.Empty;
    public Guid? MealPlanId { get; set; }
    public Guid? ProductId { get; set; }

    public string NameEn { get; set; } = string.Empty;
    public string NameRu { get; set; } = string.Empty;
    public ProductCategory Category { get; set; } = ProductCategory.Other;

    public decimal RequiredGrams { get; set; }
    public decimal InPantryGrams { get; set; }
    public decimal ToBuyGrams { get; set; }
    public string Unit { get; set; } = "g";

    public decimal? EstimatedCost { get; set; }
    public string? Currency { get; set; }
    public bool IsApproximateCost { get; set; }

    public bool IsPurchased { get; set; }
    public decimal? PaidAmount { get; set; }
    public bool TransferredToPantry { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public string GetLocalizedName(string culture)
        => string.Equals(culture, "ru", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(NameRu)
            ? NameRu
            : NameEn;
}
