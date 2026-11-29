using FoodBudget.Core.Enums;

namespace FoodBudget.Core.Entities;

/// <summary>
/// Food product or ingredient (global seed when UserId is null, or user-owned custom product).
/// </summary>
public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string? UserId { get; set; }

    public string NameEn { get; set; } = string.Empty;
    public string NameRu { get; set; } = string.Empty;
    public string? Brand { get; set; }

    public ProductType ProductType { get; set; } = ProductType.RawIngredient;
    public ProductCategory Category { get; set; } = ProductCategory.Other;

    public decimal PackageSize { get; set; } = 100m;
    public string Unit { get; set; } = "g";
    public int? BaseServings { get; set; }

    public decimal CaloriesPer100g { get; set; }
    public decimal ProteinPer100g { get; set; }
    public decimal FatPer100g { get; set; }
    public decimal CarbsPer100g { get; set; }
    public decimal FiberPer100g { get; set; }

    public bool IsLabelData { get; set; }
    public string? NutritionSource { get; set; }

    public decimal? PackagePrice { get; set; }
    public string? Currency { get; set; }
    public string? PriceSource { get; set; }
    public DateOnly? PriceLastUpdated { get; set; }

    /// <summary>
    /// Architectural placeholder for future barcode scanning; no external integration in MVP.
    /// </summary>
    public string? Barcode { get; set; }

    public List<Allergen> Allergens { get; set; } = [];
    public bool IsVegetarian { get; set; }
    public bool IsVegan { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public string GetLocalizedName(string culture)
        => string.Equals(culture, "ru", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(NameRu)
            ? NameRu
            : NameEn;
}
