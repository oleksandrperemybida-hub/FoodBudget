namespace FoodBudget.Core.Enums;

/// <summary>
/// Computed freshness status for a pantry item.
/// </summary>
public enum ExpirationStatus
{
    Unknown = 0,
    Fresh = 1,
    ExpiringSoon = 2,
    ExpiringToday = 3,
    Expired = 4
}
