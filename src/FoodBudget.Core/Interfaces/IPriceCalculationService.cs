using FoodBudget.Core.Entities;

namespace FoodBudget.Core.Interfaces;

/// <summary>
/// Result of estimating ingredient or recipe cost; Unknown when price data is missing.
/// </summary>
public sealed record RecipeCostResult(
    decimal? TotalCost,
    decimal? CostPerServing,
    decimal? CostForTargetServings,
    string? Currency,
    bool IsApproximate,
    bool HasUnknownPrices);

/// <summary>
/// Calculates ingredient, serving, and recipe costs without fabricating missing prices.
/// </summary>
public interface IPriceCalculationService
{
    decimal? CalculateIngredientCost(Product product, decimal quantityGrams);
    RecipeCostResult CalculateRecipeCost(Recipe recipe, int targetServings);
}
