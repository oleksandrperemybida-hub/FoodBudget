using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;

namespace FoodBudget.Core.Interfaces;

public sealed record ExpirationEvaluation(
    DateOnly? EffectiveDate,
    ExpirationType EffectiveType,
    ExpirationStatus Status,
    int? DaysRemaining,
    bool IsSafeToRecommend,
    bool IsEstimated,
    bool IsPastBestBeforeQualityOnly,
    string? RuleSource,
    DateOnly? RuleCheckedAt);

/// <summary>
/// Evaluates expiration status, safety rules (UseBy vs BestBefore vs Estimated),
/// storage rules, and FEFO ordering.
/// </summary>
public interface IShelfLifeService
{
    StorageRule? GetStorageRule(ProductCategory category, StorageLocation location);
    ExpirationEvaluation Evaluate(PantryItem item, DateOnly today);
    IReadOnlyList<PantryItem> OrderByFefo(IEnumerable<PantryItem> items, DateOnly today, bool safeForRecommendationOnly = false);
}
