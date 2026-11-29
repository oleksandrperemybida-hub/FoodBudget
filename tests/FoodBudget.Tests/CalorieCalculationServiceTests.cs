using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Services;

namespace FoodBudget.Tests;

public class CalorieCalculationServiceTests
{
    private readonly CalorieCalculationService _sut = new();

    [Fact]
    public void CalculateDailyTarget_MifflinStJeor_MaleMaintenance_ReturnsExpectedApproximateTarget()
    {
        var profile = new UserProfile
        {
            NutritionMode = NutritionMode.Maintenance,
            Age = 30,
            HeightCm = 180m,
            WeightKg = 80m,
            BiologicalSex = BiologicalSex.Male,
            ActivityLevel = ActivityLevel.Moderate
        };

        // BMR = 10*80 + 6.25*180 - 5*30 + 5 = 800 + 1125 - 150 + 5 = 1780
        // TDEE = 1780 * 1.55 = 2759
        var result = _sut.CalculateDailyTarget(profile);

        Assert.True(result.HasCalorieTarget);
        Assert.True(result.IsApproximate);
        Assert.False(result.IsManualOverride);
        Assert.Equal(1780m, result.BmrCalories);
        Assert.Equal(2759m, result.TdeeCalories);
        Assert.Equal(2759m, result.TargetCalories);
    }

    [Fact]
    public void CalculateDailyTarget_WeightLoss_AppliesModerateDeficitWithSafeFloor()
    {
        var profile = new UserProfile
        {
            NutritionMode = NutritionMode.WeightLoss,
            Age = 35,
            HeightCm = 160m,
            WeightKg = 52m,
            BiologicalSex = BiologicalSex.Female,
            ActivityLevel = ActivityLevel.Sedentary
        };

        // BMR = 520 + 1000 - 175 - 161 = 1184; TDEE = 1184 * 1.2 = 1420.8; 1420.8 - 213.12 = 1207.68 -> >= 1200
        var result = _sut.CalculateDailyTarget(profile);

        Assert.True(result.HasCalorieTarget);
        Assert.True(result.TargetCalories >= 1200m);
        Assert.True(result.TargetCalories < result.TdeeCalories);
    }

    [Fact]
    public void CalculateDailyTarget_MuscleGain_AddsModerateSurplus()
    {
        var profile = new UserProfile
        {
            NutritionMode = NutritionMode.MuscleGain,
            Age = 25,
            HeightCm = 175m,
            WeightKg = 70m,
            BiologicalSex = BiologicalSex.Male,
            ActivityLevel = ActivityLevel.Active
        };

        var result = _sut.CalculateDailyTarget(profile);

        Assert.True(result.HasCalorieTarget);
        Assert.Equal(result.TdeeCalories + 300m, result.TargetCalories);
    }

    [Fact]
    public void CalculateDailyTarget_FlexibleMode_WithoutManualOverride_HasNoCalorieTarget()
    {
        var profile = new UserProfile
        {
            NutritionMode = NutritionMode.Flexible,
            Age = 28,
            HeightCm = 175m,
            WeightKg = 72m
        };

        var result = _sut.CalculateDailyTarget(profile);

        Assert.False(result.HasCalorieTarget);
        Assert.Null(result.TargetCalories);
    }

    [Fact]
    public void CalculateDailyTarget_MinorInWeightLoss_AppliesSafetyRestriction()
    {
        var profile = new UserProfile
        {
            NutritionMode = NutritionMode.WeightLoss,
            Age = 16,
            HeightCm = 170m,
            WeightKg = 65m,
            ManualCalorieTarget = 1400m
        };

        var result = _sut.CalculateDailyTarget(profile);

        Assert.True(result.MinorSafetyRestrictionApplied);
        Assert.False(result.HasCalorieTarget);
        Assert.Null(result.TargetCalories);
    }

    [Fact]
    public void CalculateDailyTarget_ManualOverride_TakesPrecedenceForAdult()
    {
        var profile = new UserProfile
        {
            NutritionMode = NutritionMode.Flexible,
            Age = 28,
            ManualCalorieTarget = 2250m
        };

        var result = _sut.CalculateDailyTarget(profile);

        Assert.True(result.HasCalorieTarget);
        Assert.True(result.IsManualOverride);
        Assert.False(result.IsApproximate);
        Assert.Equal(2250m, result.TargetCalories);
    }
}
