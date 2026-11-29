namespace FoodBudget.Core.Enums;

/// <summary>
/// Audit log operation types for pantry inventory changes.
/// </summary>
public enum PantryOperationType
{
    Added = 0,
    QuantityChanged = 1,
    Used = 2,
    Opened = 3,
    LocationChanged = 4,
    Removed = 5
}
