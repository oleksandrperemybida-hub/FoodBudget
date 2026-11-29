using System.Globalization;
using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Interfaces;
using FoodBudget.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FoodBudget.Infrastructure.Services;

/// <summary>
/// Imports official reference prices (e.g. GUS Poland CSV) and records optional user-paid prices.
/// </summary>
public class ReferencePriceService(ApplicationDbContext dbContext) : IReferencePriceService
{
    public async Task<ReferencePriceImportResult> ImportFromCsvAsync(
        Stream csvStream,
        string defaultCountry = "PL",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(csvStream);

        using var reader = new StreamReader(csvStream, leaveOpen: true);
        var products = await dbContext.Products
            .Where(p => p.UserId == null)
            .ToListAsync(cancellationToken);

        int imported = 0;
        int skipped = 0;
        int unmatched = 0;
        bool headerProcessed = false;

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var delimiter = line.Contains(';') ? ';' : ',';
            var cols = line.Split(delimiter);

            if (!headerProcessed)
            {
                headerProcessed = true;
                if (cols[0].Contains("ItemName", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
            }

            // Expected format:
            // ItemName;ProductCategory;Country;Currency;PricePerUnit;Unit;UnitGrams;SourceName;SourceUrl;DataDate
            if (cols.Length < 10)
            {
                skipped++;
                continue;
            }

            var itemName = cols[0].Trim();
            var catText = cols[1].Trim();
            var country = string.IsNullOrWhiteSpace(cols[2]) ? defaultCountry : cols[2].Trim().ToUpperInvariant();
            var currency = cols[3].Trim().ToUpperInvariant();
            var unit = string.IsNullOrWhiteSpace(cols[5]) ? "kg" : cols[5].Trim().ToLowerInvariant();
            var sourceName = string.IsNullOrWhiteSpace(cols[7]) ? "GUS" : cols[7].Trim();
            var sourceUrl = string.IsNullOrWhiteSpace(cols[8]) ? null : cols[8].Trim();

            if (string.IsNullOrWhiteSpace(itemName)
                || string.IsNullOrWhiteSpace(currency)
                || !decimal.TryParse(cols[4].Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var price)
                || price <= 0m
                || !decimal.TryParse(cols[6].Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var unitGrams)
                || unitGrams <= 0m
                || !DateOnly.TryParse(cols[9].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var dataDate))
            {
                skipped++;
                continue;
            }

            var matchedProduct = products.FirstOrDefault(p =>
                string.Equals(p.NameEn, itemName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(p.NameRu, itemName, StringComparison.OrdinalIgnoreCase));

            ProductCategory? matchedCategory = Enum.TryParse<ProductCategory>(catText, ignoreCase: true, out var parsedCat)
                ? parsedCat
                : null;

            if (matchedProduct is null && !matchedCategory.HasValue)
            {
                unmatched++;
                continue;
            }

            dbContext.ReferencePrices.Add(new ReferencePrice
            {
                ProductId = matchedProduct?.Id,
                Category = matchedCategory,
                ItemName = itemName,
                Country = country,
                Currency = currency,
                PricePerUnit = decimal.Round(price, 2),
                Unit = unit,
                UnitGrams = unitGrams,
                SourceName = sourceName,
                SourceUrl = sourceUrl,
                DataDate = dataDate,
                ImportedAtUtc = DateTime.UtcNow
            });
            imported++;
        }

        if (imported > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return new ReferencePriceImportResult(imported, skipped, unmatched);
    }

    public async Task<IReadOnlyList<ReferencePrice>> GetByCountryAsync(
        string country,
        CancellationToken cancellationToken = default)
    {
        var normalized = string.IsNullOrWhiteSpace(country) ? "PL" : country.Trim().ToUpperInvariant();
        return await dbContext.ReferencePrices
            .AsNoTracking()
            .Where(r => r.Country == normalized)
            .OrderByDescending(r => r.DataDate)
            .ToListAsync(cancellationToken);
    }

    public async Task RecordUserPurchaseAsync(
        string userId,
        Guid productId,
        decimal? paidAmount,
        string? currency,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        if (paidAmount is not > 0m)
        {
            return; // Optional field skipped
        }

        await dbContext.EnsureUserExistsAsync(userId, cancellationToken);

        var product = await dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == productId && (p.UserId == null || p.UserId == userId), cancellationToken);

        if (product is null)
        {
            return;
        }

        var normalizedCurrency = string.IsNullOrWhiteSpace(currency) ? "PLN" : currency.Trim().ToUpperInvariant();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (product.UserId == userId)
        {
            product.PackagePrice = decimal.Round(paidAmount.Value, 2);
            product.Currency = normalizedCurrency;
            product.PriceSource = "User purchase";
            product.PriceLastUpdated = today;
        }
        else
        {
            // Never mutate global seed product; create a user-scoped custom override
            var userProduct = new Product
            {
                UserId = userId,
                NameEn = product.NameEn,
                NameRu = product.NameRu,
                Brand = product.Brand,
                ProductType = product.ProductType,
                Category = product.Category,
                PackageSize = product.PackageSize,
                Unit = product.Unit,
                BaseServings = product.BaseServings,
                CaloriesPer100g = product.CaloriesPer100g,
                ProteinPer100g = product.ProteinPer100g,
                FatPer100g = product.FatPer100g,
                CarbsPer100g = product.CarbsPer100g,
                FiberPer100g = product.FiberPer100g,
                IsLabelData = product.IsLabelData,
                NutritionSource = product.NutritionSource,
                PackagePrice = decimal.Round(paidAmount.Value, 2),
                Currency = normalizedCurrency,
                PriceSource = "User purchase",
                PriceLastUpdated = today,
                Allergens = product.Allergens.ToList(),
                IsVegetarian = product.IsVegetarian,
                IsVegan = product.IsVegan
            };
            dbContext.Products.Add(userProduct);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
