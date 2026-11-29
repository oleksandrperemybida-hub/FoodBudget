using FoodBudget.Core.Entities;

namespace FoodBudget.Core.Interfaces;

public sealed class MealPlanGenerateRequest
{
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public int DaysCount { get; set; } = 7;
    public int MealsPerDay { get; set; } = 3;
    public int? MaxCookingTimeMinutes { get; set; }
    public decimal? BudgetOverride { get; set; }
    public bool PreferMoreProtein { get; set; }
    public bool PreferLessTime { get; set; }
    public bool PreferMoreVeggies { get; set; }
}

public sealed record MealPlanResult(
    MealPlan? Plan,
    bool Success,
    string? FailureReasonKey,
    int KnownPriceEntriesCount,
    int TotalEntriesCount,
    decimal? TotalEstimatedCost);

/// <summary>
/// Deterministic C# meal planner honoring allergens, FEFO pantry items, nutrition modes, and budget.
/// </summary>
public interface IMealPlanningService
{
    Task<MealPlan?> GetLatestPlanAsync(string userId, CancellationToken cancellationToken = default);
    Task<MealPlanResult> GeneratePlanAsync(string userId, MealPlanGenerateRequest request, CancellationToken cancellationToken = default);
    Task<MealPlanResult> ReplanForRemainingBudgetAsync(string userId, Guid planId, decimal remainingBudget, int remainingDays, CancellationToken cancellationToken = default);
    Task<MealPlan?> ReplaceMealAsync(string userId, Guid planId, Guid entryId, CancellationToken cancellationToken = default);
    Task<MealPlan?> UpdateMealServingsAsync(string userId, Guid planId, Guid entryId, int newServings, CancellationToken cancellationToken = default);
    Task<MealPlan?> RemoveMealAsync(string userId, Guid planId, Guid entryId, CancellationToken cancellationToken = default);
    Task<MealPlan?> AddReadyProductMealAsync(string userId, Guid planId, DateOnly date, Enums.MealSlot slot, Guid productId, int servings, CancellationToken cancellationToken = default);
}
