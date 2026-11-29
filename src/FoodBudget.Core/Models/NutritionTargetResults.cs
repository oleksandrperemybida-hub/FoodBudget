namespace FoodBudget.Core.Models;

/// <summary>
/// Approximate daily calorie target result computed via Mifflin-St Jeor or manual override.
/// </summary>
public sealed record CalorieTargetResult(
    decimal? BmrCalories,
    decimal? TdeeCalories,
    decimal? TargetCalories,
    bool HasCalorieTarget,
    bool IsApproximate,
    bool IsManualOverride,
    bool MinorSafetyRestrictionApplied,
    bool MissingMetrics);

/// <summary>
/// Daily macro targets (grams) derived from calorie targets or manual user overrides.
/// </summary>
public sealed record MacroTargetResult(
    decimal? TargetCalories,
    decimal? ProteinG,
    decimal? FatG,
    decimal? CarbsG,
    decimal? FiberG,
    bool HasMacroTargets,
    bool IsApproximate,
    bool IsManualOverride);
