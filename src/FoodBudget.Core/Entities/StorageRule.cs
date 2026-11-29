using FoodBudget.Core.Enums;

namespace FoodBudget.Core.Entities;

/// <summary>
/// Reference storage guidance rule sourced from public food safety guidance (e.g. USDA FoodKeeper).
/// </summary>
public sealed record StorageRule(
    ProductCategory ProductCategory,
    StorageLocation StorageLocation,
    int RecommendedMinDays,
    int RecommendedMaxDays,
    string Source,
    DateOnly SourceCheckedAt,
    string? AdditionalInstructions = null);
