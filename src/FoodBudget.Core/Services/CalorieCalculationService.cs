using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Interfaces;
using FoodBudget.Core.Models;

namespace FoodBudget.Core.Services;

/// <summary>
/// Computes approximate daily calorie targets using the Mifflin-St Jeor equation
/// with safety guards for minors and Flexible mode.
/// </summary>
public sealed class CalorieCalculationService : ICalorieCalculationService
{
    public CalorieTargetResult CalculateDailyTarget(UserProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var isMinor = profile.Age is < 18;
        if (isMinor && profile.NutritionMode == NutritionMode.WeightLoss)
        {
            // Never suggest calorie restrictions for minors.
            return new CalorieTargetResult(
                BmrCalories: null,
                TdeeCalories: null,
                TargetCalories: null,
                HasCalorieTarget: false,
                IsApproximate: true,
                IsManualOverride: false,
                MinorSafetyRestrictionApplied: true,
                MissingMetrics: false);
        }

        if (profile.ManualCalorieTarget is > 0m)
        {
            var manual = decimal.Round(profile.ManualCalorieTarget.Value, 0, MidpointRounding.AwayFromZero);
            return new CalorieTargetResult(
                BmrCalories: null,
                TdeeCalories: null,
                TargetCalories: manual,
                HasCalorieTarget: true,
                IsApproximate: false,
                IsManualOverride: true,
                MinorSafetyRestrictionApplied: false,
                MissingMetrics: false);
        }

        if (profile.NutritionMode == NutritionMode.Flexible)
        {
            return new CalorieTargetResult(
                BmrCalories: null,
                TdeeCalories: null,
                TargetCalories: null,
                HasCalorieTarget: false,
                IsApproximate: true,
                IsManualOverride: false,
                MinorSafetyRestrictionApplied: false,
                MissingMetrics: false);
        }

        if (profile.Age is not > 0 || profile.HeightCm is not > 0m || profile.WeightKg is not > 0m)
        {
            return new CalorieTargetResult(
                BmrCalories: null,
                TdeeCalories: null,
                TargetCalories: null,
                HasCalorieTarget: false,
                IsApproximate: true,
                IsManualOverride: false,
                MinorSafetyRestrictionApplied: false,
                MissingMetrics: true);
        }

        var sexOffset = profile.BiologicalSex switch
        {
            BiologicalSex.Male => 5m,
            BiologicalSex.Female => -161m,
            _ => -78m
        };

        var bmr = (10m * profile.WeightKg.Value)
                + (6.25m * profile.HeightCm.Value)
                - (5m * profile.Age.Value)
                + sexOffset;

        var activityMultiplier = profile.ActivityLevel switch
        {
            ActivityLevel.Sedentary => 1.2m,
            ActivityLevel.Light => 1.375m,
            ActivityLevel.Moderate => 1.55m,
            ActivityLevel.Active => 1.725m,
            ActivityLevel.VeryActive => 1.9m,
            _ => 1.55m
        };

        var tdee = bmr * activityMultiplier;

        var target = profile.NutritionMode switch
        {
            NutritionMode.WeightLoss => ApplyModerateDeficit(tdee, profile.BiologicalSex),
            NutritionMode.MuscleGain => tdee + 300m,
            _ => tdee
        };

        return new CalorieTargetResult(
            BmrCalories: decimal.Round(bmr, 0, MidpointRounding.AwayFromZero),
            TdeeCalories: decimal.Round(tdee, 0, MidpointRounding.AwayFromZero),
            TargetCalories: decimal.Round(target, 0, MidpointRounding.AwayFromZero),
            HasCalorieTarget: true,
            IsApproximate: true,
            IsManualOverride: false,
            MinorSafetyRestrictionApplied: false,
            MissingMetrics: false);
    }

    private static decimal ApplyModerateDeficit(decimal tdee, BiologicalSex sex)
    {
        // Moderate ~15% deficit (capped at 450 kcal) with safe floor — never extreme deficits.
        var deficit = Math.Min(450m, tdee * 0.15m);
        var floor = sex switch
        {
            BiologicalSex.Male => 1500m,
            BiologicalSex.Female => 1200m,
            _ => 1350m
        };

        return Math.Max(floor, tdee - deficit);
    }
}
