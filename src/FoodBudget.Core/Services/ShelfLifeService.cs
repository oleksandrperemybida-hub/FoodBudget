using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Interfaces;

namespace FoodBudget.Core.Services;

/// <summary>
/// Evaluates pantry item expiration dates and FEFO priority without inventing unverified shelf lives.
/// </summary>
public sealed class ShelfLifeService : IShelfLifeService
{
    private static readonly DateOnly CheckedDate = new(2026, 11, 29);
    private const string UsdaSource = "USDA FoodKeeper";

    private static readonly IReadOnlyList<StorageRule> Rules =
    [
        new(ProductCategory.Dairy, StorageLocation.Refrigerator, 5, 7, UsdaSource, CheckedDate, "Keep refrigerated at <= 4°C."),
        new(ProductCategory.MeatPoultry, StorageLocation.Refrigerator, 1, 2, UsdaSource, CheckedDate, "Raw poultry/ground meat: 1-2 days refrigerated."),
        new(ProductCategory.MeatPoultry, StorageLocation.Freezer, 90, 270, UsdaSource, CheckedDate, "Applies only before Use By date; Use By is not extended by freezing."),
        new(ProductCategory.FishSeafood, StorageLocation.Refrigerator, 1, 2, UsdaSource, CheckedDate, "Use promptly; store on ice/coldest shelf."),
        new(ProductCategory.FishSeafood, StorageLocation.Freezer, 60, 180, UsdaSource, CheckedDate, "Applies only before Use By date."),
        new(ProductCategory.Vegetables, StorageLocation.Refrigerator, 5, 14, UsdaSource, CheckedDate),
        new(ProductCategory.Fruits, StorageLocation.Refrigerator, 5, 14, UsdaSource, CheckedDate),
        new(ProductCategory.Bakery, StorageLocation.RoomTemperature, 3, 5, UsdaSource, CheckedDate),
        new(ProductCategory.Bakery, StorageLocation.Freezer, 60, 90, UsdaSource, CheckedDate),
        new(ProductCategory.GrainsPasta, StorageLocation.Pantry, 180, 730, UsdaSource, CheckedDate, "Keep dry and sealed."),
        new(ProductCategory.LegumesNuts, StorageLocation.Pantry, 180, 365, UsdaSource, CheckedDate, "Keep dry and cool."),
        new(ProductCategory.ReadyMeals, StorageLocation.Refrigerator, 3, 4, UsdaSource, CheckedDate),
        new(ProductCategory.Frozen, StorageLocation.Freezer, 90, 180, UsdaSource, CheckedDate)
    ];

    public StorageRule? GetStorageRule(ProductCategory category, StorageLocation location)
        => Rules.FirstOrDefault(r => r.ProductCategory == category && r.StorageLocation == location);

    public ExpirationEvaluation Evaluate(PantryItem item, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(item);

        DateOnly? packageOrEstimatedDate = item.ExpirationDate;
        ExpirationType effectiveType = item.ExpirationType;
        bool isEstimated = item.ExpirationType == ExpirationType.EstimatedExpiry;
        string? ruleSource = null;
        DateOnly? ruleCheckedAt = null;

        // Package date takes priority over estimated storage rule.
        // If no package date is given, check if we have a verified rule (only when PurchaseDate is known).
        if (!packageOrEstimatedDate.HasValue)
        {
            var rule = GetStorageRule(item.Category, item.StorageLocation);
            if (rule is not null && item.PurchaseDate.HasValue)
            {
                packageOrEstimatedDate = item.PurchaseDate.Value.AddDays(rule.RecommendedMinDays);
                effectiveType = ExpirationType.EstimatedExpiry;
                isEstimated = true;
                ruleSource = rule.Source;
                ruleCheckedAt = rule.SourceCheckedAt;
            }
        }

        // For opened products, use manufacturer's UseWithinDaysAfterOpening if earlier.
        DateOnly? effectiveDate = packageOrEstimatedDate;
        if (item.OpenedAt.HasValue && item.UseWithinDaysAfterOpening is > 0)
        {
            var openedExpiry = item.OpenedAt.Value.AddDays(item.UseWithinDaysAfterOpening.Value);
            if (!effectiveDate.HasValue || openedExpiry < effectiveDate.Value)
            {
                effectiveDate = openedExpiry;
            }
        }

        if (!effectiveDate.HasValue)
        {
            return new ExpirationEvaluation(
                EffectiveDate: null,
                EffectiveType: effectiveType,
                Status: ExpirationStatus.Unknown,
                DaysRemaining: null,
                IsSafeToRecommend: true,
                IsEstimated: isEstimated,
                IsPastBestBeforeQualityOnly: false,
                RuleSource: ruleSource,
                RuleCheckedAt: ruleCheckedAt);
        }

        var daysRemaining = effectiveDate.Value.DayNumber - today.DayNumber;
        var status = daysRemaining switch
        {
            < 0 => ExpirationStatus.Expired,
            0 => ExpirationStatus.ExpiringToday,
            <= 3 => ExpirationStatus.ExpiringSoon,
            _ => ExpirationStatus.Fresh
        };

        var isPastUseBy = status == ExpirationStatus.Expired && effectiveType == ExpirationType.UseBy;
        var isPastBestBefore = status == ExpirationStatus.Expired && effectiveType == ExpirationType.BestBefore;

        return new ExpirationEvaluation(
            EffectiveDate: effectiveDate,
            EffectiveType: effectiveType,
            Status: status,
            DaysRemaining: daysRemaining,
            IsSafeToRecommend: !isPastUseBy,
            IsEstimated: isEstimated,
            IsPastBestBeforeQualityOnly: isPastBestBefore,
            RuleSource: ruleSource,
            RuleCheckedAt: ruleCheckedAt);
    }

    public IReadOnlyList<PantryItem> OrderByFefo(
        IEnumerable<PantryItem> items,
        DateOnly today,
        bool safeForRecommendationOnly = false)
    {
        ArgumentNullException.ThrowIfNull(items);

        var evaluated = items
            .Select(item => (Item: item, Eval: Evaluate(item, today)))
            .Where(x => !safeForRecommendationOnly || x.Eval.IsSafeToRecommend)
            .OrderBy(x => x.Eval.EffectiveDate.HasValue ? 0 : 1)
            .ThenBy(x => x.Eval.EffectiveDate ?? DateOnly.MaxValue)
            .ThenBy(x => x.Item.Name, StringComparer.OrdinalIgnoreCase)
            .Select(x => x.Item)
            .ToList();

        return evaluated;
    }
}
