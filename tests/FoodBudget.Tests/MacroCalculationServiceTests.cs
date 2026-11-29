using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Models;
using FoodBudget.Core.Services;

namespace FoodBudget.Tests;

public class MacroCalculationServiceTests
{
    private readonly MacroCalculationService _sut = new();

    [Fact]
    public void CalculateRecipeNutrition_ComputesTotalsAndScalesServingsFromIngredients()
    {
        var ingredients = new[]
        {
            // 200g chicken breast: 165 kcal, 31g P, 3.6g F, 0g C per 100g -> 330 kcal, 62g P, 7.2g F, 0g C
            new IngredientNutritionInput(200m, new NutritionValues(165m, 31m, 3.6m, 0m, 0m), IsLabelData: true),
            // 150g rice dry: 360 kcal, 7g P, 1g F, 78g C, 1.4g Fib per 100g -> 540 kcal, 10.5g P, 1.5g F, 117g C, 2.1g Fib
            new IngredientNutritionInput(150m, new NutritionValues(360m, 7m, 1m, 78m, 1.4m))
        };

        var summary = _sut.CalculateRecipeNutrition(ingredients, baseServings: 2, targetServings: 4);

        Assert.Equal(870m, summary.Total.Calories);
        Assert.Equal(72.5m, summary.Total.ProteinG);
        Assert.Equal(8.7m, summary.Total.FatG);
        Assert.Equal(117.0m, summary.Total.CarbsG);
        Assert.Equal(2.1m, summary.Total.FiberG);

        // Per serving (1/2 of total)
        Assert.Equal(435m, summary.PerServing.Calories);
        Assert.Equal(36.3m, summary.PerServing.ProteinG);

        // For 4 servings (2x total)
        Assert.Equal(1740m, summary.ForTargetServings.Calories);
        Assert.Equal(145.0m, summary.ForTargetServings.ProteinG);
    }

    [Fact]
    public void CalculateDailyMacroTargets_WeightLoss_Uses30_30_40Split()
    {
        var profile = new UserProfile { NutritionMode = NutritionMode.WeightLoss };
        var calorieTarget = new CalorieTargetResult(1600m, 2400m, 2000m, true, true, false, false, false);

        var macros = _sut.CalculateDailyMacroTargets(profile, calorieTarget);

        Assert.True(macros.HasMacroTargets);
        Assert.True(macros.IsApproximate);
        Assert.Equal(2000m, macros.TargetCalories);
        Assert.Equal(150m, macros.ProteinG); // 2000 * 0.30 / 4
        Assert.Equal(67m, macros.FatG);      // 2000 * 0.30 / 9
        Assert.Equal(200m, macros.CarbsG);   // 2000 * 0.40 / 4
        Assert.Equal(28m, macros.FiberG);    // 2000 / 1000 * 14
    }

    [Fact]
    public void SumDailyNutrition_AggregatesMeals()
    {
        var meals = new[]
        {
            new NutritionValues(450m, 25m, 12m, 60m, 6m),
            new NutritionValues(720m, 42m, 22m, 85m, 9m),
            new NutritionValues(530m, 30m, 18m, 58m, 7m)
        };

        var total = _sut.SumDailyNutrition(meals);

        Assert.Equal(1700m, total.Calories);
        Assert.Equal(97m, total.ProteinG);
        Assert.Equal(52m, total.FatG);
        Assert.Equal(203m, total.CarbsG);
        Assert.Equal(22m, total.FiberG);
    }
}
