using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Interfaces;
using FoodBudget.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FoodBudget.Infrastructure.Services;

/// <summary>
/// Persists pantry inventory and operation history strictly isolated by UserId.
/// </summary>
public class PantryService(ApplicationDbContext dbContext) : IPantryService
{
    public async Task<IReadOnlyList<PantryItem>> GetItemsAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return await dbContext.PantryItems
            .AsNoTracking()
            .Where(i => i.UserId == userId)
            .OrderBy(i => i.ExpirationDate ?? DateOnly.MaxValue)
            .ThenBy(i => i.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PantryTransaction>> GetHistoryAsync(string userId, int take = 50, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return await dbContext.PantryTransactions
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(cancellationToken);
    }

    public async Task<PantryItem> AddItemAsync(string userId, AddPantryItemRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentNullException.ThrowIfNull(request);

        await dbContext.EnsureUserExistsAsync(userId, cancellationToken);

        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Pantry item name is required.", nameof(request));
        }

        var item = new PantryItem
        {
            UserId = userId,
            ProductId = request.ProductId,
            Name = name,
            Category = request.Category,
            Quantity = Math.Max(0m, request.Quantity),
            Unit = string.IsNullOrWhiteSpace(request.Unit) ? "g" : request.Unit.Trim(),
            PurchaseDate = request.PurchaseDate,
            ExpirationDate = request.ExpirationDate,
            ExpirationType = request.ExpirationType,
            StorageLocation = request.StorageLocation,
            Price = request.Price is > 0m ? decimal.Round(request.Price.Value, 2) : null,
            Currency = string.IsNullOrWhiteSpace(request.Currency) ? null : request.Currency.Trim().ToUpperInvariant(),
            UseWithinDaysAfterOpening = request.UseWithinDaysAfterOpening is > 0 ? request.UseWithinDaysAfterOpening : null,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        dbContext.PantryItems.Add(item);
        dbContext.PantryTransactions.Add(new PantryTransaction
        {
            UserId = userId,
            PantryItemId = item.Id,
            ItemName = item.Name,
            OperationType = PantryOperationType.Added,
            QuantityDelta = item.Quantity,
            Notes = item.Notes,
            CreatedAtUtc = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return item;
    }

    public async Task<PantryItem?> UpdateQuantityAsync(string userId, Guid itemId, decimal newQuantity, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var item = await dbContext.PantryItems.FirstOrDefaultAsync(i => i.Id == itemId && i.UserId == userId, cancellationToken);
        if (item is null)
        {
            return null;
        }

        var clamped = Math.Max(0m, newQuantity);
        var delta = clamped - item.Quantity;
        item.Quantity = clamped;
        item.UpdatedAtUtc = DateTime.UtcNow;

        dbContext.PantryTransactions.Add(new PantryTransaction
        {
            UserId = userId,
            PantryItemId = item.Id,
            ItemName = item.Name,
            OperationType = PantryOperationType.QuantityChanged,
            QuantityDelta = delta,
            CreatedAtUtc = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return item;
    }

    public async Task<PantryItem?> MarkUsedAsync(string userId, Guid itemId, decimal usedQuantity, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var item = await dbContext.PantryItems.FirstOrDefaultAsync(i => i.Id == itemId && i.UserId == userId, cancellationToken);
        if (item is null)
        {
            return null;
        }

        var used = Math.Clamp(usedQuantity, 0m, item.Quantity);
        item.Quantity -= used;
        item.UpdatedAtUtc = DateTime.UtcNow;

        dbContext.PantryTransactions.Add(new PantryTransaction
        {
            UserId = userId,
            PantryItemId = item.Id,
            ItemName = item.Name,
            OperationType = PantryOperationType.Used,
            QuantityDelta = -used,
            CreatedAtUtc = DateTime.UtcNow
        });

        if (item.Quantity <= 0m)
        {
            dbContext.PantryItems.Remove(item);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return item.Quantity <= 0m ? null : item;
    }

    public async Task<PantryItem?> MarkOpenedAsync(string userId, Guid itemId, DateOnly openedDate, int? useWithinDays = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var item = await dbContext.PantryItems.FirstOrDefaultAsync(i => i.Id == itemId && i.UserId == userId, cancellationToken);
        if (item is null)
        {
            return null;
        }

        item.OpenedAt = openedDate;
        if (useWithinDays is > 0)
        {
            item.UseWithinDaysAfterOpening = useWithinDays;
        }
        item.UpdatedAtUtc = DateTime.UtcNow;

        dbContext.PantryTransactions.Add(new PantryTransaction
        {
            UserId = userId,
            PantryItemId = item.Id,
            ItemName = item.Name,
            OperationType = PantryOperationType.Opened,
            QuantityDelta = 0m,
            Notes = openedDate.ToString("yyyy-MM-dd"),
            CreatedAtUtc = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return item;
    }

    public async Task<PantryItem?> MoveLocationAsync(string userId, Guid itemId, StorageLocation newLocation, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var item = await dbContext.PantryItems.FirstOrDefaultAsync(i => i.Id == itemId && i.UserId == userId, cancellationToken);
        if (item is null)
        {
            return null;
        }

        var oldLocation = item.StorageLocation;
        item.StorageLocation = newLocation;
        item.UpdatedAtUtc = DateTime.UtcNow;

        dbContext.PantryTransactions.Add(new PantryTransaction
        {
            UserId = userId,
            PantryItemId = item.Id,
            ItemName = item.Name,
            OperationType = PantryOperationType.LocationChanged,
            QuantityDelta = 0m,
            Notes = $"{oldLocation} -> {newLocation}",
            CreatedAtUtc = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return item;
    }

    public async Task<bool> DeleteItemAsync(string userId, Guid itemId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var item = await dbContext.PantryItems.FirstOrDefaultAsync(i => i.Id == itemId && i.UserId == userId, cancellationToken);
        if (item is null)
        {
            return false;
        }

        dbContext.PantryTransactions.Add(new PantryTransaction
        {
            UserId = userId,
            PantryItemId = item.Id,
            ItemName = item.Name,
            OperationType = PantryOperationType.Removed,
            QuantityDelta = -item.Quantity,
            CreatedAtUtc = DateTime.UtcNow
        });

        dbContext.PantryItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
