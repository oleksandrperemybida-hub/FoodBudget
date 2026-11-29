using FoodBudget.Core.Entities;

namespace FoodBudget.Core.Interfaces;

public sealed record ReferencePriceImportResult(int ImportedCount, int SkippedCount, int UnmatchedCount);

/// <summary>
/// Imports and queries official reference food prices (e.g. GUS CSV) by country and currency.
/// </summary>
public interface IReferencePriceService
{
    Task<ReferencePriceImportResult> ImportFromCsvAsync(
        Stream csvStream,
        string defaultCountry = "PL",
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReferencePrice>> GetByCountryAsync(
        string country,
        CancellationToken cancellationToken = default);

    Task RecordUserPurchaseAsync(
        string userId,
        Guid productId,
        decimal? paidAmount,
        string? currency,
        CancellationToken cancellationToken = default);
}
