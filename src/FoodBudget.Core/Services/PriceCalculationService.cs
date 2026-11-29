using FoodBudget.Core.Entities;
using FoodBudget.Core.Interfaces;

namespace FoodBudget.Core.Services;

/// <summary>
/// Computes ingredient and recipe costs strictly in native currency without fabricating prices
/// or converting g &lt;-&gt; ml without a density factor.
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

        var packageGrams = ToGrams(product.PackageSize, product.Unit);
        if (packageGrams <= 0m)
        {
            return null;
        }

        var cost = product.PackagePrice.Value * (quantityGrams / packageGrams);
        return decimal.Round(cost, 2, MidpointRounding.AwayFromZero);
    }

    public ResolvedIngredientCost ResolveIngredientCost(
        Product product,
        decimal quantityGrams,
        string userCountry,
        string userCurrency,
        decimal calibrationFactor,
        IReadOnlyList<ReferencePrice> referencePrices)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(referencePrices);

        if (quantityGrams <= 0m)
        {
            return new ResolvedIngredientCost(null, null, PriceSourceKind.Unknown, false, null, null);
        }

        var normalizedCurrency = string.IsNullOrWhiteSpace(userCurrency) ? "PLN" : userCurrency.Trim().ToUpperInvariant();
        var normalizedCountry = string.IsNullOrWhiteSpace(userCountry) ? "PL" : userCountry.Trim().ToUpperInvariant();
        var safeFactor = calibrationFactor > 0m ? calibrationFactor : 1.0m;

        // Priority 1: User-entered price in matching currency
        if (product.PackagePrice is > 0m
            && string.Equals(product.Currency, normalizedCurrency, StringComparison.OrdinalIgnoreCase))
        {
            var userCost = CalculateIngredientCost(product, quantityGrams);
            if (userCost.HasValue)
            {
                return new ResolvedIngredientCost(
                    Cost: userCost.Value,
                    Currency: normalizedCurrency,
                    SourceKind: PriceSourceKind.UserEntered,
                    IsApproximate: false,
                    SourceName: product.PriceSource,
                    DataDate: product.PriceLastUpdated);
            }
        }

        // Priority 2: Official reference price for user's Country + Currency * calibrationFactor
        var refMatch = referencePrices
            .Where(r => string.Equals(r.Country, normalizedCountry, StringComparison.OrdinalIgnoreCase)
                     && string.Equals(r.Currency, normalizedCurrency, StringComparison.OrdinalIgnoreCase)
                     && r.PricePerUnit > 0m
                     && r.UnitGrams > 0m)
            .OrderByDescending(r => r.ProductId == product.Id)
            .ThenByDescending(r => r.DataDate)
            .FirstOrDefault(r => r.ProductId == product.Id || r.Category == product.Category);

        if (refMatch is not null)
        {
            var rawCost = refMatch.PricePerUnit * (quantityGrams / refMatch.UnitGrams) * safeFactor;
            return new ResolvedIngredientCost(
                Cost: decimal.Round(rawCost, 2, MidpointRounding.AwayFromZero),
                Currency: normalizedCurrency,
                SourceKind: PriceSourceKind.ReferenceCalibrated,
                IsApproximate: true,
                SourceName: refMatch.SourceName,
                DataDate: refMatch.DataDate);
        }

        // Priority 3: Unknown
        return new ResolvedIngredientCost(null, null, PriceSourceKind.Unknown, false, null, null);
    }

    public RecipeCostResult CalculateRecipeCost(Recipe recipe, int targetServings)
        => CalculateRecipeCost(recipe, targetServings, "PL", "PLN", 1.0m, []);

    public RecipeCostResult CalculateRecipeCost(
        Recipe recipe,
        int targetServings,
        string userCountry,
        string userCurrency,
        decimal calibrationFactor,
        IReadOnlyList<ReferencePrice> referencePrices)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        ArgumentNullException.ThrowIfNull(referencePrices);

        var safeBase = Math.Max(1, recipe.BaseServings);
        var safeTarget = Math.Max(1, targetServings);
        var totalCount = recipe.Ingredients.Count;

        if (totalCount == 0)
        {
            return new RecipeCostResult(null, null, null, null, true, true, 0, 0);
        }

        decimal total = 0m;
        int knownCount = 0;
        bool usedReference = false;
        string? sourceName = null;
        DateOnly? latestDate = null;
        string? currency = null;

        foreach (var item in recipe.Ingredients)
        {
            if (item.Product is null)
            {
                continue;
            }

            var resolved = ResolveIngredientCost(
                item.Product,
                item.Grams,
                userCountry,
                userCurrency,
                calibrationFactor,
                referencePrices);

            if (!resolved.Cost.HasValue)
            {
                continue;
            }

            knownCount++;
            total += resolved.Cost.Value;
            currency ??= resolved.Currency;

            if (resolved.SourceKind == PriceSourceKind.ReferenceCalibrated)
            {
                usedReference = true;
                sourceName ??= resolved.SourceName;
                if (resolved.DataDate.HasValue && (!latestDate.HasValue || resolved.DataDate.Value > latestDate.Value))
                {
                    latestDate = resolved.DataDate.Value;
                }
            }
        }

        var hasUnknown = knownCount < totalCount;
        if (knownCount == 0)
        {
            return new RecipeCostResult(
                TotalCost: null,
                CostPerServing: null,
                CostForTargetServings: null,
                Currency: currency,
                IsApproximate: true,
                HasUnknownPrices: true,
                KnownPriceIngredientsCount: 0,
                TotalIngredientsCount: totalCount);
        }

        var totalRounded = decimal.Round(total, 2, MidpointRounding.AwayFromZero);
        var perServing = decimal.Round(totalRounded / safeBase, 2, MidpointRounding.AwayFromZero);
        var forTarget = decimal.Round(perServing * safeTarget, 2, MidpointRounding.AwayFromZero);

        return new RecipeCostResult(
            TotalCost: totalRounded,
            CostPerServing: perServing,
            CostForTargetServings: forTarget,
            Currency: currency ?? userCurrency,
            IsApproximate: usedReference || hasUnknown,
            HasUnknownPrices: hasUnknown,
            KnownPriceIngredientsCount: knownCount,
            TotalIngredientsCount: totalCount,
            SourceName: sourceName,
            DataDate: latestDate);
    }

    private static decimal ToGrams(decimal size, string unit)
        => unit.Trim().ToLowerInvariant() switch
        {
            "g" => size,
            "kg" => size * 1000m,
            _ => 0m
        };
}
