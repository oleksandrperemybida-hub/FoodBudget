using System.Globalization;
using System.Text;
using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Interfaces;
using FoodBudget.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FoodBudget.Infrastructure.Services;

/// <summary>
/// Aggregates meal plan ingredients, subtracts safe pantry stock, estimates prices,
/// transfers purchased items into Pantry, and exports CSV.
/// </summary>
public class ShoppingListService(
    ApplicationDbContext dbContext,
    IUserProfileService profileService,
    IPantryService pantryService,
    IShelfLifeService shelfLifeService,
    IPriceCalculationService priceService,
    IReferencePriceService referencePriceService) : IShoppingListService
{
    public async Task<IReadOnlyList<ShoppingListItem>> GetItemsAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return await dbContext.ShoppingListItems
            .AsNoTracking()
            .Where(i => i.UserId == userId)
            .OrderBy(i => i.IsPurchased)
            .ThenBy(i => i.Category)
            .ThenBy(i => i.NameEn)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ShoppingListItem>> GenerateFromLatestPlanAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var plan = await dbContext.MealPlans
            .AsNoTracking()
            .Include(p => p.Entries)
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var existing = await dbContext.ShoppingListItems
            .Where(i => i.UserId == userId)
            .ToListAsync(cancellationToken);
        if (existing.Count > 0)
        {
            dbContext.ShoppingListItems.RemoveRange(existing);
        }

        if (plan is null || plan.Entries.Count == 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return [];
        }

        var recipeIds = plan.Entries.Where(e => e.RecipeId.HasValue).Select(e => e.RecipeId!.Value).Distinct().ToList();
        var recipes = await dbContext.Recipes
            .AsNoTracking()
            .Include(r => r.Ingredients)
            .ThenInclude(i => i.Product)
            .Where(r => recipeIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        var productIds = plan.Entries.Where(e => e.ProductId.HasValue).Select(e => e.ProductId!.Value).Distinct().ToList();
        var directProducts = await dbContext.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        // Aggregate required grams per ProductId
        var aggregated = new Dictionary<Guid, (Product Product, decimal RequiredGrams)>();
        foreach (var entry in plan.Entries)
        {
            if (entry.RecipeId.HasValue && recipes.TryGetValue(entry.RecipeId.Value, out var recipe))
            {
                var scale = (decimal)Math.Max(1, entry.Servings) / Math.Max(1, recipe.BaseServings);
                foreach (var ing in recipe.Ingredients)
                {
                    if (ing.Product is null || ing.Grams <= 0m) continue;
                    var grams = ing.Grams * scale;
                    if (aggregated.TryGetValue(ing.ProductId, out var current))
                    {
                        aggregated[ing.ProductId] = (current.Product, current.RequiredGrams + grams);
                    }
                    else
                    {
                        aggregated[ing.ProductId] = (ing.Product, grams);
                    }
                }
            }
            else if (entry.ProductId.HasValue && directProducts.TryGetValue(entry.ProductId.Value, out var prod))
            {
                var servingGrams = prod.PackageSize > 0m ? prod.PackageSize / Math.Max(1, prod.BaseServings ?? 1) : 100m;
                var grams = servingGrams * Math.Max(1, entry.Servings);
                if (aggregated.TryGetValue(prod.Id, out var current))
                {
                    aggregated[prod.Id] = (current.Product, current.RequiredGrams + grams);
                }
                else
                {
                    aggregated[prod.Id] = (prod, grams);
                }
            }
        }

        var profile = await profileService.GetOrCreateAsync(userId, cancellationToken: cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var pantryItems = await pantryService.GetItemsAsync(userId, cancellationToken);
        var safePantry = shelfLifeService.OrderByFefo(pantryItems, today, safeForRecommendationOnly: true);
        var refPrices = await referencePriceService.GetByCountryAsync(profile.Country, cancellationToken);

        var newItems = new List<ShoppingListItem>();
        foreach (var (prodId, (product, reqGrams)) in aggregated)
        {
            var requiredRounded = decimal.Round(reqGrams, 1);

            // Sum matching safe pantry stock (in grams/kg)
            var inPantryGrams = safePantry
                .Where(p => p.ProductId == prodId
                         || p.Name.Equals(product.NameEn, StringComparison.OrdinalIgnoreCase)
                         || p.Name.Equals(product.NameRu, StringComparison.OrdinalIgnoreCase))
                .Sum(p => p.Unit.Trim().ToLowerInvariant() switch
                {
                    "kg" => p.Quantity * 1000m,
                    "g" => p.Quantity,
                    _ => 0m
                });

            var inPantryRounded = decimal.Round(inPantryGrams, 1);
            var toBuy = Math.Max(0m, decimal.Round(requiredRounded - inPantryRounded, 1));

            var resolved = toBuy > 0m
                ? priceService.ResolveIngredientCost(product, toBuy, profile.Country, profile.Currency, profile.PriceCalibrationFactor, refPrices)
                : new ResolvedIngredientCost(0m, profile.Currency, PriceSourceKind.UserEntered, false, null, null);

            var item = new ShoppingListItem
            {
                UserId = userId,
                MealPlanId = plan.Id,
                ProductId = prodId,
                NameEn = product.NameEn,
                NameRu = product.NameRu,
                Category = product.Category,
                RequiredGrams = requiredRounded,
                InPantryGrams = inPantryRounded,
                ToBuyGrams = toBuy,
                Unit = "g",
                EstimatedCost = resolved.Cost,
                Currency = resolved.Currency,
                IsApproximateCost = resolved.IsApproximate,
                IsPurchased = toBuy <= 0m,
                CreatedAtUtc = DateTime.UtcNow
            };

            newItems.Add(item);
            dbContext.ShoppingListItems.Add(item);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetItemsAsync(userId, cancellationToken);
    }

    public async Task<ShoppingListItem?> TogglePurchasedAsync(
        string userId,
        Guid itemId,
        bool isPurchased,
        decimal? paidAmount = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var item = await dbContext.ShoppingListItems
            .FirstOrDefaultAsync(i => i.Id == itemId && i.UserId == userId, cancellationToken);

        if (item is null)
        {
            return null;
        }

        item.IsPurchased = isPurchased;
        item.PaidAmount = isPurchased && paidAmount is > 0m ? decimal.Round(paidAmount.Value, 2) : null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return item;
    }

    public async Task<int> TransferPurchasedToPantryAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var toTransfer = await dbContext.ShoppingListItems
            .Where(i => i.UserId == userId && i.IsPurchased && !i.TransferredToPantry && i.ToBuyGrams > 0m)
            .ToListAsync(cancellationToken);

        if (toTransfer.Count == 0)
        {
            return 0;
        }

        var profile = await profileService.GetOrCreateAsync(userId, cancellationToken: cancellationToken);
        var nameCulture = profile.PreferredCulture;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        foreach (var item in toTransfer)
        {
            await pantryService.AddItemAsync(userId, new AddPantryItemRequest
            {
                ProductId = item.ProductId,
                Name = item.GetLocalizedName(nameCulture),
                Category = item.Category,
                Quantity = item.ToBuyGrams,
                Unit = item.Unit,
                PurchaseDate = today,
                ExpirationType = ExpirationType.EstimatedExpiry,
                StorageLocation = StorageLocation.Pantry,
                Price = item.PaidAmount,
                Currency = item.Currency ?? profile.Currency
            }, cancellationToken);

            if (item.ProductId.HasValue && item.PaidAmount is > 0m)
            {
                await referencePriceService.RecordUserPurchaseAsync(
                    userId,
                    item.ProductId.Value,
                    item.PaidAmount,
                    item.Currency ?? profile.Currency,
                    cancellationToken);
            }

            item.TransferredToPantry = true;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return toTransfer.Count;
    }

    public string ExportCsv(IEnumerable<ShoppingListItem> items, string culture)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Name,Category,RequiredGrams,InPantryGrams,ToBuyGrams,EstimatedCost,Currency,Purchased");
        foreach (var item in items)
        {
            var name = EscapeCsv(item.GetLocalizedName(culture));
            var cost = item.EstimatedCost?.ToString("0.00", CultureInfo.InvariantCulture) ?? "Unknown";
            sb.AppendLine(string.Join(',',
                name,
                item.Category,
                item.RequiredGrams.ToString("0.##", CultureInfo.InvariantCulture),
                item.InPantryGrams.ToString("0.##", CultureInfo.InvariantCulture),
                item.ToBuyGrams.ToString("0.##", CultureInfo.InvariantCulture),
                cost,
                item.Currency ?? "",
                item.IsPurchased ? "Yes" : "No"));
        }
        return sb.ToString();
    }

    private static string EscapeCsv(string value)
        => value.Contains(',') || value.Contains('"')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
}
