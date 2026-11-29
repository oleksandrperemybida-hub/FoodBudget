using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Interfaces;
using FoodBudget.Core.Models;

namespace FoodBudget.Core.Services;

/// <summary>
/// Computes daily macro targets and aggregates recipe/daily nutrition from ingredients.
/// </summary>
public sealed class MacroCalculationService : IMacroCalculationService
{
    public MacroTargetResult CalculateDailyMacroTargets(UserProfile profile, CalorieTargetResult calorieTarget)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(calorieTarget);

        var hasManualMacros = profile.ManualProteinG is > 0m
            || profile.ManualFatG is > 0m
            || profile.ManualCarbsG is > 0m;

        if (hasManualMacros)
        {
            var p = profile.ManualProteinG ?? 0m;
            var f = profile.ManualFatG ?? 0m;
            var c = profile.ManualCarbsG ?? 0m;
            var fib = profile.ManualFiberG ?? (calorieTarget.TargetCalories is > 0m ? decimal.Round(calorieTarget.TargetCalories.Value / 1000m * 14m, 1) : 25m);
            var kcal = calorieTarget.TargetCalories ?? decimal.Round((p * 4m) + (f * 9m) + (c * 4m), 0, MidpointRounding.AwayFromZero);

            return new MacroTargetResult(
                TargetCalories: kcal,
                ProteinG: decimal.Round(p, 1),
                FatG: decimal.Round(f, 1),
                CarbsG: decimal.Round(c, 1),
                FiberG: decimal.Round(fib, 1),
                HasMacroTargets: true,
                IsApproximate: false,
                IsManualOverride: true);
        }

        if (!calorieTarget.HasCalorieTarget || calorieTarget.TargetCalories is not > 0m)
        {
            return new MacroTargetResult(
                TargetCalories: null,
                ProteinG: null,
                FatG: null,
                CarbsG: null,
                FiberG: null,
                HasMacroTargets: false,
                IsApproximate: true,
                IsManualOverride: false);
        }

        var targetKcal = calorieTarget.TargetCalories.Value;
        var (proteinRatio, fatRatio, carbsRatio) = profile.NutritionMode switch
        {
            NutritionMode.WeightLoss => (0.30m, 0.30m, 0.40m),
            NutritionMode.MuscleGain => (0.30m, 0.25m, 0.45m),
            NutritionMode.Maintenance => (0.25m, 0.30m, 0.45m),
            _ => (0.20m, 0.30m, 0.50m)
        };

        var proteinG = decimal.Round(targetKcal * proteinRatio / 4m, 0, MidpointRounding.AwayFromZero);
        var fatG = decimal.Round(targetKcal * fatRatio / 9m, 0, MidpointRounding.AwayFromZero);
        var carbsG = decimal.Round(targetKcal * carbsRatio / 4m, 0, MidpointRounding.AwayFromZero);
        var fiberG = decimal.Round(targetKcal / 1000m * 14m, 0, MidpointRounding.AwayFromZero);

        return new MacroTargetResult(
            TargetCalories: targetKcal,
            ProteinG: proteinG,
            FatG: fatG,
            CarbsG: carbsG,
            FiberG: fiberG,
            HasMacroTargets: true,
            IsApproximate: true,
            IsManualOverride: false);
    }

    public RecipeNutritionSummary CalculateRecipeNutrition(
        IEnumerable<IngredientNutritionInput> ingredients,
        int baseServings,
        int targetServings)
    {
        ArgumentNullException.ThrowIfNull(ingredients);

        var safeBase = Math.Max(1, baseServings);
        var safeTarget = Math.Max(1, targetServings);

        var total = NutritionValues.Zero;
        foreach (var item in ingredients)
        {
            if (item.Grams <= 0m)
            {
                continue;
            }

            var factor = item.Grams / 100m;
            total = total.Add(item.Per100g.Scale(factor));
        }

        var perServing = total.Scale(1m / safeBase);
        var forTarget = perServing.Scale(safeTarget);

        return new RecipeNutritionSummary(
            Total: total.Round(),
            PerServing: perServing.Round(),
            ForTargetServings: forTarget.Round(),
            BaseServings: safeBase,
            TargetServings: safeTarget);
    }

    public NutritionValues SumDailyNutrition(IEnumerable<NutritionValues> meals)
    {
        ArgumentNullException.ThrowIfNull(meals);

        var total = NutritionValues.Zero;
        foreach (var meal in meals)
        {
            total = total.Add(meal);
        }

        return total.Round();
    }
}
