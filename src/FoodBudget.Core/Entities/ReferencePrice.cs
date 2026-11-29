using FoodBudget.Core.Enums;

namespace FoodBudget.Core.Entities;

/// <summary>
/// Official or imported reference food price (e.g. from Poland GUS DBW/BDL CSV)
/// scoped by country and native currency without cross-currency conversion.
/// </summary>
public class ReferencePrice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ProductId { get; set; }
    public Product? Product { get; set; }
    public ProductCategory? Category { get; set; }

    public string ItemName { get; set; } = string.Empty;
    public string Country { get; set; } = "PL";
    public string Currency { get; set; } = "PLN";

    public decimal PricePerUnit { get; set; }
    public string Unit { get; set; } = "kg";
    public decimal UnitGrams { get; set; } = 1000m;

    public string SourceName { get; set; } = string.Empty;
    public string? SourceUrl { get; set; }
    public DateOnly DataDate { get; set; }
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
}
