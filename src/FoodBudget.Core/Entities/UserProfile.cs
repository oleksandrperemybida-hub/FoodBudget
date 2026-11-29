using FoodBudget.Core.Enums;

namespace FoodBudget.Core.Entities;

/// <summary>
/// User nutrition, household, budget, and preference settings isolated by UserId.
/// </summary>
public class UserProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = string.Empty;

    public string? DisplayName { get; set; }
    public string PreferredCulture { get; set; } = "en";
    public string Country { get; set; } = "PL";
    public string Currency { get; set; } = "PLN";
    public string TimeZoneId { get; set; } = "Europe/Warsaw";
    public MeasurementSystem MeasurementSystem { get; set; } = MeasurementSystem.Metric;

    public int HouseholdSize { get; set; } = 1;
    public decimal BudgetAmount { get; set; } = 200m;
    public BudgetPeriod BudgetPeriod { get; set; } = BudgetPeriod.Weekly;
    public decimal? WeeklyFoodSpendEstimate { get; set; }
    public decimal PriceCalibrationFactor { get; set; } = 1.00m;
    public NutritionMode NutritionMode { get; set; } = NutritionMode.Flexible;

    public int? Age { get; set; }
    public decimal? HeightCm { get; set; }
    public decimal? WeightKg { get; set; }
    public ActivityLevel ActivityLevel { get; set; } = ActivityLevel.Moderate;
    public BiologicalSex BiologicalSex { get; set; } = BiologicalSex.Unspecified;

    public decimal? ManualCalorieTarget { get; set; }
    public decimal? ManualProteinG { get; set; }
    public decimal? ManualFatG { get; set; }
    public decimal? ManualCarbsG { get; set; }
    public decimal? ManualFiberG { get; set; }

    public List<string> ExcludedProducts { get; set; } = [];
    public List<string> FavoriteProducts { get; set; } = [];

    public bool OnboardingCompleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
