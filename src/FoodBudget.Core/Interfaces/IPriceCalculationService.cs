using FoodBudget.Core.Entities;

namespace FoodBudget.Core.Interfaces;

public enum PriceSourceKind
{
    Unknown = 0,
    UserEntered = 1,
    ReferenceCalibrated = 2
}

public sealed record ResolvedIngredientCost(
    decimal? Cost,
    string? Currency,
    PriceSourceKind SourceKind,
    bool IsApproximate,
    string? SourceName,
    DateOnly? DataDate);

/// <summary>
/// Result of estimating recipe cost; tracks how many ingredients have known prices.
/// </summary>
public sealed record RecipeCostResult(
    decimal? TotalCost,
    decimal? CostPerServing,
    decimal? CostForTargetServings,
    string? Currency,
    bool IsApproximate,
    bool HasUnknownPrices,
    int KnownPriceIngredientsCount = 0,
    int TotalIngredientsCount = 0,
    string? SourceName = null,
    DateOnly? DataDate = null);

/// <summary>
/// Calculates ingredient and recipe costs using:
/// (1) user-entered price, (2) country/currency-matched reference price * calibration factor, or (3) Unknown.
/// </summary>
public interface IPriceCalculationService
{
    decimal? CalculateIngredientCost(Product product, decimal quantityGrams);

    ResolvedIngredientCost ResolveIngredientCost(
        Product product,
        decimal quantityGrams,
        string userCountry,
        string userCurrency,
        decimal calibrationFactor,
        IReadOnlyList<ReferencePrice> referencePrices);

    RecipeCostResult CalculateRecipeCost(Recipe recipe, int targetServings);

    RecipeCostResult CalculateRecipeCost(
        Recipe recipe,
        int targetServings,
        string userCountry,
        string userCurrency,
        decimal calibrationFactor,
        IReadOnlyList<ReferencePrice> referencePrices);
}
