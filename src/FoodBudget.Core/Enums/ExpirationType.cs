namespace FoodBudget.Core.Enums;

/// <summary>
/// Distinct expiration date semantics; never mix UseBy (safety) with BestBefore (quality).
/// </summary>
public enum ExpirationType
{
    UseBy = 0,
    BestBefore = 1,
    EstimatedExpiry = 2
}
