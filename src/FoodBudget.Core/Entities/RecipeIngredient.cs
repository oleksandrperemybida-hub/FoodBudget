namespace FoodBudget.Core.Entities;

/// <summary>
/// Links a recipe to a product with exact gram weight for nutrition and price computation.
/// </summary>
public class RecipeIngredient
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RecipeId { get; set; }
    public Recipe? Recipe { get; set; }

    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    public decimal Grams { get; set; }
    public decimal DisplayQuantity { get; set; }
    public string DisplayUnit { get; set; } = "g";
}
