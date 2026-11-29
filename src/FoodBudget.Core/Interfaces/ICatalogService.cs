using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;

namespace FoodBudget.Core.Interfaces;

/// <summary>
/// Input model for creating a user-owned custom product.
/// </summary>
public sealed class CreateProductRequest
{
    public string NameEn { get; set; } = string.Empty;
    public string NameRu { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public ProductType ProductType { get; set; } = ProductType.RawIngredient;
    public ProductCategory Category { get; set; } = ProductCategory.Other;
    public decimal PackageSize { get; set; } = 100m;
    public string Unit { get; set; } = "g";
    public int? BaseServings { get; set; }
    public decimal CaloriesPer100g { get; set; }
    public decimal ProteinPer100g { get; set; }
    public decimal FatPer100g { get; set; }
    public decimal CarbsPer100g { get; set; }
    public decimal FiberPer100g { get; set; }
    public bool IsLabelData { get; set; } = true;
    public decimal? PackagePrice { get; set; }
    public string? Currency { get; set; } = "PLN";
    public List<Allergen> Allergens { get; set; } = [];
    public bool IsVegetarian { get; set; }
    public bool IsVegan { get; set; }
}

/// <summary>
/// Input model for creating a user-owned custom recipe.
/// </summary>
public sealed class CreateRecipeRequest
{
    public string NameEn { get; set; } = string.Empty;
    public string NameRu { get; set; } = string.Empty;
    public string DescriptionEn { get; set; } = string.Empty;
    public string DescriptionRu { get; set; } = string.Empty;
    public string InstructionsEn { get; set; } = string.Empty;
    public string InstructionsRu { get; set; } = string.Empty;
    public RecipeCategory Category { get; set; } = RecipeCategory.Dinner;
    public RecipeType RecipeType { get; set; } = RecipeType.FullCooking;
    public string CuisineEn { get; set; } = "Homemade";
    public string CuisineRu { get; set; } = "Домашняя";
    public int CookingTimeMinutes { get; set; } = 20;
    public int BaseServings { get; set; } = 2;
    public List<(Guid ProductId, decimal Grams)> Ingredients { get; set; } = [];
}

/// <summary>
/// Queries and manages global seed and user-scoped products and recipes.
/// </summary>
public interface ICatalogService
{
    Task<IReadOnlyList<Product>> GetProductsAsync(
        string? userId,
        string? search = null,
        ProductCategory? category = null,
        ProductType? type = null,
        CancellationToken cancellationToken = default);

    Task<Product> CreateCustomProductAsync(
        string userId,
        CreateProductRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Recipe>> GetRecipesAsync(
        string? userId,
        string? search = null,
        RecipeCategory? category = null,
        RecipeType? type = null,
        IReadOnlyCollection<Allergen>? excludedAllergens = null,
        bool vegetarianOnly = false,
        bool veganOnly = false,
        CancellationToken cancellationToken = default);

    Task<Recipe?> GetRecipeByIdAsync(
        Guid recipeId,
        string? userId,
        CancellationToken cancellationToken = default);

    Task<Recipe> CreateCustomRecipeAsync(
        string userId,
        CreateRecipeRequest request,
        CancellationToken cancellationToken = default);
}
