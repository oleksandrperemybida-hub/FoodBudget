using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Core.Interfaces;
using FoodBudget.Core.Models;
using FoodBudget.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FoodBudget.Infrastructure.Services;

/// <summary>
/// Deterministic C# meal planner honoring allergens, FEFO pantry items, nutrition modes, and budget.
/// </summary>
public class MealPlanningService(
    ApplicationDbContext dbContext,
    IUserProfileService profileService,
    ICatalogService catalogService,
    IPantryService pantryService,
    IShelfLifeService shelfLifeService,
    IMacroCalculationService macroService,
    IPriceCalculationService priceService,
    IReferencePriceService referencePriceService) : IMealPlanningService
{
    public async Task<MealPlan?> GetLatestPlanAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return await dbContext.MealPlans
            .AsNoTracking()
            .Include(p => p.Entries.OrderBy(e => e.Date).ThenBy(e => e.MealSlot))
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<MealPlanResult> GeneratePlanAsync(
        string userId,
        MealPlanGenerateRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentNullException.ThrowIfNull(request);

        var profile = await profileService.GetOrCreateAsync(userId, cancellationToken: cancellationToken);
        var days = Math.Clamp(request.DaysCount, 1, 7);
        var mealsPerDay = Math.Clamp(request.MealsPerDay, 2, 4);
        var servings = Math.Max(1, profile.HouseholdSize);

        var allRecipes = await catalogService.GetRecipesAsync(
            userId,
            excludedAllergens: profile.Allergens,
            vegetarianOnly: profile.IsVegetarian,
            veganOnly: profile.IsVegan,
            cancellationToken: cancellationToken);

        var candidates = FilterByForbiddenAndTime(allRecipes, profile, request.MaxCookingTimeMinutes);
        if (candidates.Count == 0)
        {
            return new MealPlanResult(null, false, "Planner_NoMatchingRecipes", 0, 0, null);
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var pantryItems = await pantryService.GetItemsAsync(userId, cancellationToken);
        var safeFefoPantry = shelfLifeService.OrderByFefo(pantryItems, today, safeForRecommendationOnly: true);
        var refPrices = await referencePriceService.GetByCountryAsync(profile.Country, cancellationToken);

        var budgetLimit = request.BudgetOverride ?? NormalizeBudgetForPeriod(profile.BudgetAmount, profile.BudgetPeriod, days);

        var plan = new MealPlan
        {
            UserId = userId,
            StartDate = request.StartDate,
            DaysCount = days,
            Servings = servings,
            MealsPerDay = mealsPerDay,
            BudgetLimit = budgetLimit,
            Currency = profile.Currency,
            CreatedAtUtc = DateTime.UtcNow
        };

        var slots = GetSlotsForCount(mealsPerDay);
        var usedCounts = new Dictionary<Guid, int>();

        for (var d = 0; d < days; d++)
        {
            var date = request.StartDate.AddDays(d);
            foreach (var slot in slots)
            {
                var scored = candidates
                    .Select(r => ScoreRecipe(r, slot, profile, safeFefoPantry, refPrices, servings, request, usedCounts, today, tightBudget: false))
                    .OrderByDescending(x => x.Score)
                    .First();

                usedCounts[scored.Recipe.Id] = usedCounts.GetValueOrDefault(scored.Recipe.Id) + 1;
                plan.Entries.Add(BuildEntry(plan.Id, date, slot, scored.Recipe, servings, scored.Nutrition, scored.Cost, scored.UsesPantry));
            }
        }

        dbContext.MealPlans.Add(plan);
        await dbContext.SaveChangesAsync(cancellationToken);

        return SummarizeResult(plan);
    }

    public async Task<MealPlanResult> ReplanForRemainingBudgetAsync(
        string userId,
        Guid planId,
        decimal remainingBudget,
        int remainingDays,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var plan = await dbContext.MealPlans
            .Include(p => p.Entries)
            .FirstOrDefaultAsync(p => p.Id == planId && p.UserId == userId, cancellationToken);

        if (plan is null)
        {
            return new MealPlanResult(null, false, "Planner_PlanNotFound", 0, 0, null);
        }

        var profile = await profileService.GetOrCreateAsync(userId, cancellationToken: cancellationToken);
        var allRecipes = await catalogService.GetRecipesAsync(
            userId,
            excludedAllergens: profile.Allergens,
            vegetarianOnly: profile.IsVegetarian,
            veganOnly: profile.IsVegan,
            cancellationToken: cancellationToken);

        var candidates = FilterByForbiddenAndTime(allRecipes, profile, maxCookingTime: null);
        if (candidates.Count == 0)
        {
            return new MealPlanResult(null, false, "Planner_NoMatchingRecipes", 0, 0, null);
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var pantryItems = await pantryService.GetItemsAsync(userId, cancellationToken);
        var safeFefoPantry = shelfLifeService.OrderByFefo(pantryItems, today, safeForRecommendationOnly: true);
        var refPrices = await referencePriceService.GetByCountryAsync(profile.Country, cancellationToken);

        var daysToReplan = Math.Clamp(remainingDays, 1, plan.DaysCount);
        var cutoffDate = plan.StartDate.AddDays(plan.DaysCount - daysToReplan);
        var slotsToKeep = plan.Entries.Where(e => e.Date < cutoffDate).ToList();
        var entriesToReplace = plan.Entries.Where(e => e.Date >= cutoffDate).ToList();

        dbContext.MealPlanEntries.RemoveRange(entriesToReplace);
        foreach (var oldEntry in entriesToReplace)
        {
            plan.Entries.Remove(oldEntry);
        }

        var slots = GetSlotsForCount(plan.MealsPerDay);
        var usedCounts = new Dictionary<Guid, int>();
        var dummyReq = new MealPlanGenerateRequest();

        for (var d = 0; d < daysToReplan; d++)
        {
            var date = cutoffDate.AddDays(d);
            foreach (var slot in slots)
            {
                var scored = candidates
                    .Select(r => ScoreRecipe(r, slot, profile, safeFefoPantry, refPrices, plan.Servings, dummyReq, usedCounts, today, tightBudget: true))
                    .OrderByDescending(x => x.Score)
                    .First();

                usedCounts[scored.Recipe.Id] = usedCounts.GetValueOrDefault(scored.Recipe.Id) + 1;
                var entry = BuildEntry(plan.Id, date, slot, scored.Recipe, plan.Servings, scored.Nutrition, scored.Cost, scored.UsesPantry);
                plan.Entries.Add(entry);
                dbContext.MealPlanEntries.Add(entry);
            }
        }

        plan.BudgetLimit = Math.Max(0m, decimal.Round(remainingBudget, 2));
        await dbContext.SaveChangesAsync(cancellationToken);

        return SummarizeResult(plan);
    }

    public async Task<MealPlan?> ReplaceMealAsync(string userId, Guid planId, Guid entryId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var plan = await dbContext.MealPlans
            .Include(p => p.Entries)
            .FirstOrDefaultAsync(p => p.Id == planId && p.UserId == userId, cancellationToken);

        var entry = plan?.Entries.FirstOrDefault(e => e.Id == entryId);
        if (plan is null || entry is null)
        {
            return null;
        }

        var profile = await profileService.GetOrCreateAsync(userId, cancellationToken: cancellationToken);
        var allRecipes = await catalogService.GetRecipesAsync(
            userId,
            excludedAllergens: profile.Allergens,
            vegetarianOnly: profile.IsVegetarian,
            veganOnly: profile.IsVegan,
            cancellationToken: cancellationToken);

        var candidates = FilterByForbiddenAndTime(allRecipes, profile, maxCookingTime: null)
            .Where(r => r.Id != entry.RecipeId)
            .ToList();

        if (candidates.Count == 0)
        {
            return plan;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var pantryItems = await pantryService.GetItemsAsync(userId, cancellationToken);
        var safeFefoPantry = shelfLifeService.OrderByFefo(pantryItems, today, safeForRecommendationOnly: true);
        var refPrices = await referencePriceService.GetByCountryAsync(profile.Country, cancellationToken);
        var usedCounts = plan.Entries.Where(e => e.RecipeId.HasValue).GroupBy(e => e.RecipeId!.Value).ToDictionary(g => g.Key, g => g.Count());

        var picked = candidates
            .Select(r => ScoreRecipe(r, entry.MealSlot, profile, safeFefoPantry, refPrices, entry.Servings, new MealPlanGenerateRequest(), usedCounts, today, tightBudget: false))
            .OrderByDescending(x => x.Score)
            .First();

        entry.RecipeId = picked.Recipe.Id;
        entry.ProductId = null;
        entry.TitleEn = picked.Recipe.NameEn;
        entry.TitleRu = picked.Recipe.NameRu;
        entry.CookingTimeMinutes = picked.Recipe.CookingTimeMinutes;
        entry.CaloriesPerServing = picked.Nutrition.Calories;
        entry.ProteinPerServing = picked.Nutrition.ProteinG;
        entry.FatPerServing = picked.Nutrition.FatG;
        entry.CarbsPerServing = picked.Nutrition.CarbsG;
        entry.EstimatedCost = picked.Cost.CostForTargetServings;
        entry.Currency = picked.Cost.Currency;
        entry.IsApproximateCost = picked.Cost.IsApproximate;
        entry.UsesPantryItems = picked.UsesPantry;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetLatestPlanAsync(userId, cancellationToken);
    }

    public async Task<MealPlan?> UpdateMealServingsAsync(string userId, Guid planId, Guid entryId, int newServings, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var plan = await dbContext.MealPlans
            .Include(p => p.Entries)
            .FirstOrDefaultAsync(p => p.Id == planId && p.UserId == userId, cancellationToken);

        var entry = plan?.Entries.FirstOrDefault(e => e.Id == entryId);
        if (plan is null || entry is null)
        {
            return null;
        }

        var oldServings = Math.Max(1, entry.Servings);
        var clamped = Math.Clamp(newServings, 1, 20);
        if (entry.EstimatedCost.HasValue)
        {
            var perServingCost = entry.EstimatedCost.Value / oldServings;
            entry.EstimatedCost = decimal.Round(perServingCost * clamped, 2);
        }

        entry.Servings = clamped;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetLatestPlanAsync(userId, cancellationToken);
    }

    public async Task<MealPlan?> RemoveMealAsync(string userId, Guid planId, Guid entryId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var plan = await dbContext.MealPlans
            .Include(p => p.Entries)
            .FirstOrDefaultAsync(p => p.Id == planId && p.UserId == userId, cancellationToken);

        var entry = plan?.Entries.FirstOrDefault(e => e.Id == entryId);
        if (plan is null || entry is null)
        {
            return null;
        }

        plan.Entries.Remove(entry);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetLatestPlanAsync(userId, cancellationToken);
    }

    public async Task<MealPlan?> AddReadyProductMealAsync(
        string userId,
        Guid planId,
        DateOnly date,
        MealSlot slot,
        Guid productId,
        int servings,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var plan = await dbContext.MealPlans
            .Include(p => p.Entries)
            .FirstOrDefaultAsync(p => p.Id == planId && p.UserId == userId, cancellationToken);

        var product = await dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId && (p.UserId == null || p.UserId == userId), cancellationToken);

        if (plan is null || product is null)
        {
            return null;
        }

        var profile = await profileService.GetOrCreateAsync(userId, cancellationToken: cancellationToken);
        var refPrices = await referencePriceService.GetByCountryAsync(profile.Country, cancellationToken);
        var servingGrams = product.PackageSize > 0m ? product.PackageSize / Math.Max(1, product.BaseServings ?? 1) : 100m;
        var factor = servingGrams / 100m;
        var safeServings = Math.Clamp(servings, 1, 20);

        var cost = priceService.ResolveIngredientCost(
            product,
            servingGrams * safeServings,
            profile.Country,
            profile.Currency,
            profile.PriceCalibrationFactor,
            refPrices);

        plan.Entries.Add(new MealPlanEntry
        {
            MealPlanId = plan.Id,
            Date = date,
            MealSlot = slot,
            ProductId = product.Id,
            TitleEn = product.NameEn,
            TitleRu = product.NameRu,
            Servings = safeServings,
            CookingTimeMinutes = 5,
            CaloriesPerServing = decimal.Round(product.CaloriesPer100g * factor, 0),
            ProteinPerServing = decimal.Round(product.ProteinPer100g * factor, 1),
            FatPerServing = decimal.Round(product.FatPer100g * factor, 1),
            CarbsPerServing = decimal.Round(product.CarbsPer100g * factor, 1),
            EstimatedCost = cost.Cost,
            Currency = cost.Currency,
            IsApproximateCost = cost.IsApproximate,
            UsesPantryItems = false
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetLatestPlanAsync(userId, cancellationToken);
    }

    private List<Recipe> FilterByForbiddenAndTime(IReadOnlyList<Recipe> recipes, UserProfile profile, int? maxCookingTime)
    {
        var forbidden = SplitTerms(profile.ForbiddenFoods);

        return recipes.Where(r =>
        {
            if (maxCookingTime is > 0 && r.CookingTimeMinutes > maxCookingTime.Value)
            {
                return false;
            }

            if (forbidden.Count > 0)
            {
                var matchesForbidden = r.Ingredients.Any(i =>
                    i.Product is not null && forbidden.Any(f =>
                        i.Product.NameEn.Contains(f, StringComparison.OrdinalIgnoreCase)
                        || i.Product.NameRu.Contains(f, StringComparison.OrdinalIgnoreCase)));
                if (matchesForbidden)
                {
                    return false;
                }
            }

            return true;
        }).ToList();
    }

    private (Recipe Recipe, decimal Score, NutritionValues Nutrition, RecipeCostResult Cost, bool UsesPantry) ScoreRecipe(
        Recipe recipe,
        MealSlot slot,
        UserProfile profile,
        IReadOnlyList<PantryItem> safeFefoPantry,
        IReadOnlyList<ReferencePrice> refPrices,
        int servings,
        MealPlanGenerateRequest request,
        Dictionary<Guid, int> usedCounts,
        DateOnly today,
        bool tightBudget)
    {
        decimal score = 0m;

        // Slot match
        var slotMatches = slot switch
        {
            MealSlot.Breakfast => recipe.Category == RecipeCategory.Breakfast,
            MealSlot.Lunch => recipe.Category is RecipeCategory.Lunch or RecipeCategory.Soup or RecipeCategory.Salad or RecipeCategory.QuickMeal,
            MealSlot.Dinner => recipe.Category is RecipeCategory.Dinner or RecipeCategory.QuickMeal or RecipeCategory.Soup,
            MealSlot.Snack => recipe.Category is RecipeCategory.Snack or RecipeCategory.Dessert or RecipeCategory.Salad,
            _ => true
        };
        score += slotMatches ? 40m : 0m;

        // Nutrition per serving
        var inputs = recipe.Ingredients
            .Where(i => i.Product is not null)
            .Select(i => new IngredientNutritionInput(
                i.Grams,
                new NutritionValues(i.Product!.CaloriesPer100g, i.Product.ProteinPer100g, i.Product.FatPer100g, i.Product.CarbsPer100g, i.Product.FiberPer100g),
                i.Product.IsLabelData));
        var nutrition = macroService.CalculateRecipeNutrition(inputs, recipe.BaseServings, 1).PerServing;

        // Cost
        var cost = priceService.CalculateRecipeCost(recipe, servings, profile.Country, profile.Currency, profile.PriceCalibrationFactor, refPrices);
        if (cost.CostPerServing.HasValue)
        {
            score -= cost.CostPerServing.Value * (tightBudget ? 4.0m : 1.0m);
        }

        // Priority 2 & 5: FEFO Pantry match
        bool usesPantry = false;
        foreach (var ing in recipe.Ingredients)
        {
            if (ing.Product is null) continue;
            var match = safeFefoPantry.FirstOrDefault(p =>
                p.ProductId == ing.ProductId
                || p.Name.Contains(ing.Product.NameEn, StringComparison.OrdinalIgnoreCase)
                || p.Name.Contains(ing.Product.NameRu, StringComparison.OrdinalIgnoreCase));

            if (match is not null)
            {
                usesPantry = true;
                var eval = shelfLifeService.Evaluate(match, today);
                score += eval.Status switch
                {
                    ExpirationStatus.ExpiringToday => 50m,
                    ExpirationStatus.ExpiringSoon => 35m,
                    _ => 18m
                };
            }
        }

        // Priority 3 & Flexible optional filters
        if (profile.NutritionMode == NutritionMode.MuscleGain || request.PreferMoreProtein)
        {
            score += nutrition.ProteinG * 0.6m;
        }
        else if (profile.NutritionMode == NutritionMode.WeightLoss && nutrition.Calories <= 550m)
        {
            score += 12m;
        }

        if (request.PreferLessTime)
        {
            score += Math.Max(0, 30 - recipe.CookingTimeMinutes) * 0.8m;
        }

        if (request.PreferMoreVeggies && recipe.Ingredients.Any(i => i.Product?.Category == ProductCategory.Vegetables))
        {
            score += 15m;
        }

        // Priority 7: Favorites & Disliked
        var favorites = SplitTerms(profile.FavoriteFoods);
        var disliked = SplitTerms(profile.DislikedFoods);
        var cuisines = SplitTerms(profile.FavoriteCuisines);

        if (cuisines.Any(c => recipe.CuisineEn.Contains(c, StringComparison.OrdinalIgnoreCase) || recipe.CuisineRu.Contains(c, StringComparison.OrdinalIgnoreCase)))
        {
            score += 12m;
        }

        foreach (var ing in recipe.Ingredients)
        {
            if (ing.Product is null) continue;
            if (favorites.Any(f => ing.Product.NameEn.Contains(f, StringComparison.OrdinalIgnoreCase) || ing.Product.NameRu.Contains(f, StringComparison.OrdinalIgnoreCase)))
            {
                score += 10m;
            }
            if (disliked.Any(d => ing.Product.NameEn.Contains(d, StringComparison.OrdinalIgnoreCase) || ing.Product.NameRu.Contains(d, StringComparison.OrdinalIgnoreCase)))
            {
                score -= 25m;
            }
        }

        // Priority 8: Variety
        var used = usedCounts.GetValueOrDefault(recipe.Id);
        score -= used * 28m;

        return (recipe, score, nutrition, cost, usesPantry);
    }

    private static MealPlanEntry BuildEntry(
        Guid planId,
        DateOnly date,
        MealSlot slot,
        Recipe recipe,
        int servings,
        NutritionValues nutrition,
        RecipeCostResult cost,
        bool usesPantry) => new()
    {
        MealPlanId = planId,
        Date = date,
        MealSlot = slot,
        RecipeId = recipe.Id,
        TitleEn = recipe.NameEn,
        TitleRu = recipe.NameRu,
        Servings = servings,
        CookingTimeMinutes = recipe.CookingTimeMinutes,
        CaloriesPerServing = nutrition.Calories,
        ProteinPerServing = nutrition.ProteinG,
        FatPerServing = nutrition.FatG,
        CarbsPerServing = nutrition.CarbsG,
        EstimatedCost = cost.CostForTargetServings,
        Currency = cost.Currency,
        IsApproximateCost = cost.IsApproximate,
        UsesPantryItems = usesPantry
    };

    private static MealPlanResult SummarizeResult(MealPlan plan)
    {
        var known = plan.Entries.Count(e => e.EstimatedCost.HasValue);
        var totalCost = known > 0 ? plan.Entries.Where(e => e.EstimatedCost.HasValue).Sum(e => e.EstimatedCost!.Value) : (decimal?)null;
        return new MealPlanResult(plan, true, null, known, plan.Entries.Count, totalCost);
    }

    private static decimal? NormalizeBudgetForPeriod(decimal budget, BudgetPeriod period, int days)
    {
        if (budget <= 0m) return null;
        var daily = period switch
        {
            BudgetPeriod.Daily => budget,
            BudgetPeriod.Weekly => budget / 7m,
            BudgetPeriod.Monthly => budget / 30m,
            _ => budget / 7m
        };
        return decimal.Round(daily * days, 2);
    }

    private static IReadOnlyList<MealSlot> GetSlotsForCount(int mealsPerDay) => mealsPerDay switch
    {
        2 => [MealSlot.Breakfast, MealSlot.Dinner],
        4 => [MealSlot.Breakfast, MealSlot.Lunch, MealSlot.Dinner, MealSlot.Snack],
        _ => [MealSlot.Breakfast, MealSlot.Lunch, MealSlot.Dinner]
    };

    private static List<string> SplitTerms(string? raw)
        => string.IsNullOrWhiteSpace(raw)
            ? []
            : raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
}
