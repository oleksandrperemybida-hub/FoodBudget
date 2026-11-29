using FoodBudget.Core.Enums;

namespace FoodBudget.Core.Entities;

/// <summary>
/// Single planned meal in a MealPlan (links to a Recipe or a ready-to-eat Product).
/// </summary>
public class MealPlanEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MealPlanId { get; set; }
    public MealPlan? MealPlan { get; set; }

    public DateOnly Date { get; set; }
    public MealSlot MealSlot { get; set; }

    public Guid? RecipeId { get; set; }
    public Recipe? Recipe { get; set; }

    public Guid? ProductId { get; set; }
    public Product? Product { get; set; }

    public string TitleEn { get; set; } = string.Empty;
    public string TitleRu { get; set; } = string.Empty;
    public int Servings { get; set; } = 1;
    public int CookingTimeMinutes { get; set; }

    public decimal CaloriesPerServing { get; set; }
    public decimal ProteinPerServing { get; set; }
    public decimal FatPerServing { get; set; }
    public decimal CarbsPerServing { get; set; }

    public decimal? EstimatedCost { get; set; }
    public string? Currency { get; set; }
    public bool IsApproximateCost { get; set; }
    public bool UsesPantryItems { get; set; }

    public string GetLocalizedTitle(string culture)
        => string.Equals(culture, "ru", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(TitleRu)
            ? TitleRu
            : TitleEn;
}
