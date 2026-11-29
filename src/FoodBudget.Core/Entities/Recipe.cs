using FoodBudget.Core.Enums;

namespace FoodBudget.Core.Entities;

/// <summary>
/// Bilingual recipe (global seed when UserId is null, or user-created custom recipe).
/// </summary>
public class Recipe
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string? UserId { get; set; }

    public string NameEn { get; set; } = string.Empty;
    public string NameRu { get; set; } = string.Empty;
    public string DescriptionEn { get; set; } = string.Empty;
    public string DescriptionRu { get; set; } = string.Empty;
    public string InstructionsEn { get; set; } = string.Empty;
    public string InstructionsRu { get; set; } = string.Empty;

    public string ImageKey { get; set; } = "recipes";
    public RecipeCategory Category { get; set; } = RecipeCategory.Dinner;
    public RecipeType RecipeType { get; set; } = RecipeType.FullCooking;
    public string CuisineEn { get; set; } = "International";
    public string CuisineRu { get; set; } = "Интернациональная";

    public int CookingTimeMinutes { get; set; } = 20;
    public int BaseServings { get; set; } = 2;

    public List<Allergen> Allergens { get; set; } = [];
    public bool IsVegetarian { get; set; }
    public bool IsVegan { get; set; }

    public List<RecipeIngredient> Ingredients { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public string GetLocalizedName(string culture)
        => string.Equals(culture, "ru", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(NameRu)
            ? NameRu
            : NameEn;

    public string GetLocalizedDescription(string culture)
        => string.Equals(culture, "ru", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(DescriptionRu)
            ? DescriptionRu
            : DescriptionEn;

    public string GetLocalizedInstructions(string culture)
        => string.Equals(culture, "ru", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(InstructionsRu)
            ? InstructionsRu
            : InstructionsEn;

    public string GetLocalizedCuisine(string culture)
        => string.Equals(culture, "ru", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(CuisineRu)
            ? CuisineRu
            : CuisineEn;
}
