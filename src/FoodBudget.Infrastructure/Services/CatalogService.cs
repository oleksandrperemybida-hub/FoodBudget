using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Interfaces;
using FoodBudget.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FoodBudget.Infrastructure.Services;

/// <summary>
/// Provides access to global seed catalog items and user-owned custom products and recipes.
/// </summary>
public class CatalogService(ApplicationDbContext dbContext) : ICatalogService
{
    public async Task<IReadOnlyList<Product>> GetProductsAsync(
        string? userId,
        string? search = null,
        ProductCategory? category = null,
        ProductType? type = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Products
            .AsNoTracking()
            .Where(p => p.UserId == null || (userId != null && p.UserId == userId));

        if (category.HasValue)
        {
            query = query.Where(p => p.Category == category.Value);
        }

        if (type.HasValue)
        {
            query = query.Where(p => p.ProductType == type.Value);
        }

        var list = await query
            .OrderBy(p => p.NameEn)
            .ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            list = list.Where(p =>
                p.NameEn.Contains(term, StringComparison.OrdinalIgnoreCase)
                || p.NameRu.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrWhiteSpace(p.Brand) && p.Brand.Contains(term, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        return list;
    }

    public async Task<Product> CreateCustomProductAsync(
        string userId,
        CreateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentNullException.ThrowIfNull(request);

        var nameEn = string.IsNullOrWhiteSpace(request.NameEn) ? request.NameRu.Trim() : request.NameEn.Trim();
        var nameRu = string.IsNullOrWhiteSpace(request.NameRu) ? nameEn : request.NameRu.Trim();

        var product = new Product
        {
            UserId = userId,
            NameEn = nameEn,
            NameRu = nameRu,
            Brand = string.IsNullOrWhiteSpace(request.Brand) ? null : request.Brand.Trim(),
            ProductType = request.ProductType,
            Category = request.Category,
            PackageSize = request.PackageSize > 0m ? request.PackageSize : 100m,
            Unit = string.IsNullOrWhiteSpace(request.Unit) ? "g" : request.Unit.Trim(),
            BaseServings = request.BaseServings,
            CaloriesPer100g = Math.Max(0m, request.CaloriesPer100g),
            ProteinPer100g = Math.Max(0m, request.ProteinPer100g),
            FatPer100g = Math.Max(0m, request.FatPer100g),
            CarbsPer100g = Math.Max(0m, request.CarbsPer100g),
            FiberPer100g = Math.Max(0m, request.FiberPer100g),
            IsLabelData = request.IsLabelData,
            NutritionSource = request.IsLabelData ? "User label" : "User estimate",
            PackagePrice = request.PackagePrice is > 0m ? decimal.Round(request.PackagePrice.Value, 2) : null,
            Currency = string.IsNullOrWhiteSpace(request.Currency) ? "PLN" : request.Currency.Trim().ToUpperInvariant(),
            PriceSource = request.PackagePrice is > 0m ? "User input" : null,
            PriceLastUpdated = request.PackagePrice is > 0m ? DateOnly.FromDateTime(DateTime.UtcNow) : null,
            Allergens = request.Allergens.Distinct().ToList(),
            IsVegan = request.IsVegan,
            IsVegetarian = request.IsVegetarian || request.IsVegan,
            CreatedAtUtc = DateTime.UtcNow
        };

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(cancellationToken);
        return product;
    }

    public async Task<IReadOnlyList<Recipe>> GetRecipesAsync(
        string? userId,
        string? search = null,
        RecipeCategory? category = null,
        RecipeType? type = null,
        IReadOnlyCollection<Allergen>? excludedAllergens = null,
        bool vegetarianOnly = false,
        bool veganOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Recipes
            .AsNoTracking()
            .Include(r => r.Ingredients)
            .ThenInclude(i => i.Product)
            .Where(r => r.UserId == null || (userId != null && r.UserId == userId));

        if (category.HasValue)
        {
            query = query.Where(r => r.Category == category.Value);
        }

        if (type.HasValue)
        {
            query = query.Where(r => r.RecipeType == type.Value);
        }

        if (veganOnly)
        {
            query = query.Where(r => r.IsVegan);
        }
        else if (vegetarianOnly)
        {
            query = query.Where(r => r.IsVegetarian || r.IsVegan);
        }

        var list = await query
            .OrderBy(r => r.NameEn)
            .ToListAsync(cancellationToken);

        if (excludedAllergens is { Count: > 0 })
        {
            var excludedSet = excludedAllergens.ToHashSet();
            list = list.Where(r =>
                !r.Allergens.Any(a => excludedSet.Contains(a))
                && !r.Ingredients.Any(i => i.Product is not null && i.Product.Allergens.Any(a => excludedSet.Contains(a))))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            list = list.Where(r =>
                r.NameEn.Contains(term, StringComparison.OrdinalIgnoreCase)
                || r.NameRu.Contains(term, StringComparison.OrdinalIgnoreCase)
                || r.CuisineEn.Contains(term, StringComparison.OrdinalIgnoreCase)
                || r.CuisineRu.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return list;
    }

    public async Task<Recipe?> GetRecipeByIdAsync(
        Guid recipeId,
        string? userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Recipes
            .AsNoTracking()
            .Include(r => r.Ingredients)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(
                r => r.Id == recipeId && (r.UserId == null || (userId != null && r.UserId == userId)),
                cancellationToken);
    }

    public async Task<Recipe> CreateCustomRecipeAsync(
        string userId,
        CreateRecipeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentNullException.ThrowIfNull(request);

        var productIds = request.Ingredients.Select(i => i.ProductId).Distinct().ToList();
        var products = await dbContext.Products
            .Where(p => productIds.Contains(p.Id) && (p.UserId == null || p.UserId == userId))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var nameEn = string.IsNullOrWhiteSpace(request.NameEn) ? request.NameRu.Trim() : request.NameEn.Trim();
        var nameRu = string.IsNullOrWhiteSpace(request.NameRu) ? nameEn : request.NameRu.Trim();

        var recipe = new Recipe
        {
            UserId = userId,
            NameEn = nameEn,
            NameRu = nameRu,
            DescriptionEn = request.DescriptionEn.Trim(),
            DescriptionRu = string.IsNullOrWhiteSpace(request.DescriptionRu) ? request.DescriptionEn.Trim() : request.DescriptionRu.Trim(),
            InstructionsEn = request.InstructionsEn.Trim(),
            InstructionsRu = string.IsNullOrWhiteSpace(request.InstructionsRu) ? request.InstructionsEn.Trim() : request.InstructionsRu.Trim(),
            Category = request.Category,
            RecipeType = request.RecipeType,
            CuisineEn = string.IsNullOrWhiteSpace(request.CuisineEn) ? "Homemade" : request.CuisineEn.Trim(),
            CuisineRu = string.IsNullOrWhiteSpace(request.CuisineRu) ? "Домашняя" : request.CuisineRu.Trim(),
            CookingTimeMinutes = Math.Max(1, request.CookingTimeMinutes),
            BaseServings = Math.Max(1, request.BaseServings),
            CreatedAtUtc = DateTime.UtcNow
        };

        var allergens = new HashSet<Allergen>();
        var isVeg = true;
        var isVegan = true;

        foreach (var (productId, grams) in request.Ingredients)
        {
            if (grams <= 0m || !products.TryGetValue(productId, out var product))
            {
                continue;
            }

            recipe.Ingredients.Add(new RecipeIngredient
            {
                RecipeId = recipe.Id,
                ProductId = productId,
                Grams = grams,
                DisplayQuantity = grams,
                DisplayUnit = "g"
            });

            foreach (var a in product.Allergens)
            {
                allergens.Add(a);
            }

            if (!product.IsVegetarian) isVeg = false;
            if (!product.IsVegan) isVegan = false;
        }

        recipe.Allergens = allergens.ToList();
        recipe.IsVegetarian = isVeg;
        recipe.IsVegan = isVegan;

        dbContext.Recipes.Add(recipe);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await GetRecipeByIdAsync(recipe.Id, userId, cancellationToken))!;
    }
}
