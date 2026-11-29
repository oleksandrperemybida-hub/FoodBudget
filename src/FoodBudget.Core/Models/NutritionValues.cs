namespace FoodBudget.Core.Models;

/// <summary>
/// Nutritional breakdown for a product, ingredient, recipe, or daily total.
/// </summary>
public sealed record NutritionValues(
    decimal Calories,
    decimal ProteinG,
    decimal FatG,
    decimal CarbsG,
    decimal FiberG = 0m)
{
    public static readonly NutritionValues Zero = new(0m, 0m, 0m, 0m, 0m);

    public NutritionValues Add(NutritionValues other)
        => new(
            Calories + other.Calories,
            ProteinG + other.ProteinG,
            FatG + other.FatG,
            CarbsG + other.CarbsG,
            FiberG + other.FiberG);

    public NutritionValues Scale(decimal factor)
        => new(
            Calories * factor,
            ProteinG * factor,
            FatG * factor,
            CarbsG * factor,
            FiberG * factor);

    public NutritionValues Round(int decimals = 1)
        => new(
            decimal.Round(Calories, 0, MidpointRounding.AwayFromZero),
            decimal.Round(ProteinG, decimals, MidpointRounding.AwayFromZero),
            decimal.Round(FatG, decimals, MidpointRounding.AwayFromZero),
            decimal.Round(CarbsG, decimals, MidpointRounding.AwayFromZero),
            decimal.Round(FiberG, decimals, MidpointRounding.AwayFromZero));
}
