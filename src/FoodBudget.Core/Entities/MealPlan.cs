namespace FoodBudget.Core.Entities;

/// <summary>
/// Persisted meal plan for a user over 1 to 7 days, strictly isolated by UserId.
/// </summary>
public class MealPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public int DaysCount { get; set; } = 7;
    public int Servings { get; set; } = 1;
    public int MealsPerDay { get; set; } = 3;
    public decimal? BudgetLimit { get; set; }
    public string Currency { get; set; } = "PLN";
    public List<MealPlanEntry> Entries { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
