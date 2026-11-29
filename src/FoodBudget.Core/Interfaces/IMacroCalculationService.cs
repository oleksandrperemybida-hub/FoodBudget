using FoodBudget.Core.Entities;
using FoodBudget.Core.Models;

namespace FoodBudget.Core.Interfaces;

/// <summary>
/// Calculates macro targets and aggregates recipe/daily nutrition from ingredients.
/// </summary>
public interface IMacroCalculationService
{
    MacroTargetResult CalculateDailyMacroTargets(UserProfile profile, CalorieTargetResult calorieTarget);
    RecipeNutritionSummary CalculateRecipeNutrition(IEnumerable<IngredientNutritionInput> ingredients, int baseServings, int targetServings);
    NutritionValues SumDailyNutrition(IEnumerable<NutritionValues> meals);
}
