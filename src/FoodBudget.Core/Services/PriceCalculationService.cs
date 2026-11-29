using FoodBudget.Core.Entities;
using FoodBudget.Core.Interfaces;

namespace FoodBudget.Core.Services;

/// <summary>
/// Computes ingredient and recipe costs from package prices without fabricating missing data
/// or converting incompatible units (g vs ml) without a density factor.
/// </summary>
public sealed class PriceCalculationService : IPriceCalculationService
{
    public decimal? CalculateIngredientCost(Product product, decimal quantityGrams)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (quantityGrams <= 0m || product.PackagePrice is not > 0m || product.PackageSize <= 0m)
        {
            return null;
        }

        // Only compute directly when package unit is grams ("g") or kilograms ("kg").
        // Never convert g <-> ml without an explicit density factor.
        var packageGrams = product.Unit.Trim().ToLowerInvariant() switch
        {
            "g" => product.PackageSize,
            "kg" => product.PackageSize * 1000m,
            _ => 0m
        };

        if (packageGrams <= 0m)
        {
            return null;
        }

        var cost = product.PackagePrice.Value * (quantityGrams / packageGrams);
        return decimal.Round(cost, 2, MidpointRounding.AwayFromZero);
    }

    public RecipeCostResult CalculateRecipeCost(Recipe recipe, int targetServings)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        var safeBase = Math.Max(1, recipe.BaseServings);
        var safeTarget = Math.Max(1, targetServings);

        if (recipe.Ingredients.Count == 0)
        {
            return new RecipeCostResult(null, null, null, null, IsApproximate: true, HasUnknownPrices: true);
        }

        decimal total = 0m;
        string? currency = null;
        var hasUnknown = false;

        foreach (var item in recipe.Ingredients)
        {
            if (item.Product is null)
            {
                hasUnknown = true;
                continue;
            }

            var cost = CalculateIngredientCost(item.Product, item.Grams);
            if (cost is null)
            {
                hasUnknown = true;
                continue;
            }

            if (currency is null && !string.IsNullOrWhiteSpace(item.Product.Currency))
            {
                currency = item.Product.Currency;
            }
            else if (currency is not null && !string.IsNullOrWhiteSpace(item.Product.Currency)
                && !string.Equals(currency, item.Product.Currency, StringComparison.OrdinalIgnoreCase))
            {
                hasUnknown = true;
                continue;
            }

            total += cost.Value;
        }

        if (hasUnknown)
        {
            return new RecipeCostResult(null, null, null, currency, IsApproximate: true, HasUnknownPrices: true);
        }

        var totalRounded = decimal.Round(total, 2, MidpointRounding.AwayFromZero);
        var perServing = decimal.Round(totalRounded / safeBase, 2, MidpointRounding.AwayFromZero);
        var forTarget = decimal.Round(perServing * safeTarget, 2, MidpointRounding.AwayFromZero);

        return new RecipeCostResult(
            TotalCost: totalRounded,
            CostPerServing: perServing,
            CostForTargetServings: forTarget,
            Currency: currency ?? "PLN",
            IsApproximate: true,
            HasUnknownPrices: false);
    }
}
