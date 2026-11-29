namespace FoodBudget.Core.Models;

/// <summary>
/// Ingredient weight and per-100g nutrition data used to compute recipe totals.
/// </summary>
public sealed record IngredientNutritionInput(
    decimal Grams,
    NutritionValues Per100g,
    bool IsLabelData = false);

/// <summary>
/// Computed recipe nutrition totals, per-serving values, and scaled values for a target serving count.
/// </summary>
public sealed record RecipeNutritionSummary(
    NutritionValues Total,
    NutritionValues PerServing,
    NutritionValues ForTargetServings,
    int BaseServings,
    int TargetServings);
