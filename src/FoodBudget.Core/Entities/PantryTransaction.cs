using FoodBudget.Core.Enums;

namespace FoodBudget.Core.Entities;

/// <summary>
/// Audit history entry for every pantry operation.
/// </summary>
public class PantryTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = string.Empty;
    public Guid PantryItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public PantryOperationType OperationType { get; set; }
    public decimal QuantityDelta { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
