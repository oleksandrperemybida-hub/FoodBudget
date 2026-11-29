using FoodBudget.Core.Entities;

namespace FoodBudget.Core.Services;

/// <summary>
/// Matches user-entered product terms (excluded or favorite) against RU/EN ingredient and recipe names
/// using normalization, bilingual synonyms, and root/stem matching.
/// </summary>
public static class IngredientMatcher
{
    private static readonly string[][] SynonymGroups =
    [
        ["виноград", "виноградн", "grape", "grapes", "raisin", "изюм"],
        ["молоко", "молочн", "milk", "dairy"],
        ["яйцо", "яйца", "яичн", "egg", "eggs"],
        ["курица", "куриц", "курин", "chicken"],
        ["индейка", "индейк", "индеек", "turkey"],
        ["говядина", "говяж", "beef"],
        ["свинина", "свин", "pork"],
        ["рыба", "рыбн", "лосось", "тунец", "fish", "salmon", "tuna"],
        ["арахис", "peanut", "peanuts"],
        ["орех", "орехи", "nut", "nuts", "walnut", "almond"],
        ["сыр", "сырн", "cheese", "gouda", "гауда"],
        ["творог", "творож", "cottage cheese", "tvorog"],
        ["йогурт", "yogurt"],
        ["помидор", "томат", "томатн", "tomato", "tomatoes", "passata"],
        ["огурец", "огурц", "cucumber", "cucumbers"],
        ["лук", "луков", "onion", "onions"],
        ["картофель", "картошк", "potato", "potatoes"],
        ["морковь", "морков", "carrot", "carrots"],
        ["чеснок", "чесноч", "garlic"],
        ["гриб", "грибы", "шампиньон", "mushroom", "mushrooms"],
        ["капуста", "капуст", "cabbage"],
        ["свекла", "свёкл", "beet", "beetroot"],
        ["перец", "перц", "pepper", "bell pepper"],
        ["брокколи", "broccoli"],
        ["шпинат", "spinach"],
        ["кабачок", "цукини", "zucchini"],
        ["рис", "рисов", "rice"],
        ["гречка", "гречнев", "buckwheat"],
        ["овсянка", "овсян", "oats", "oatmeal"],
        ["хлеб", "хлебн", "bread"],
        ["макароны", "паста", "pasta"],
        ["тортилья", "тортиль", "tortilla"],
        ["чечевица", "чечевич", "lentil", "lentils"],
        ["нут", "chickpea", "chickpeas"],
        ["фасоль", "beans", "black beans"],
        ["кукуруза", "кукуруз", "corn"],
        ["яблоко", "яблок", "apple", "apples"],
        ["банан", "banana", "bananas"],
        ["соя", "соев", "soy"],
        ["масло", "oil", "olive oil"]
    ];

    public static bool RecipeMatchesAnyTerm(Recipe recipe, IReadOnlyCollection<string>? terms)
    {
        if (terms is null || terms.Count == 0)
        {
            return false;
        }

        var searchableTexts = new List<string>
        {
            recipe.NameEn,
            recipe.NameRu,
            recipe.DescriptionEn,
            recipe.DescriptionRu
        };

        foreach (var ing in recipe.Ingredients)
        {
            if (ing.Product is not null)
            {
                searchableTexts.Add(ing.Product.NameEn);
                searchableTexts.Add(ing.Product.NameRu);
                if (!string.IsNullOrWhiteSpace(ing.Product.Brand))
                {
                    searchableTexts.Add(ing.Product.Brand);
                }
            }
        }

        return terms.Any(term => TextListMatchesTerm(searchableTexts, term));
    }

    public static bool ProductMatchesAnyTerm(Product product, IReadOnlyCollection<string>? terms)
    {
        if (terms is null || terms.Count == 0)
        {
            return false;
        }

        var texts = new[] { product.NameEn, product.NameRu, product.Brand ?? string.Empty };
        return terms.Any(term => TextListMatchesTerm(texts, term));
    }

    private static bool TextListMatchesTerm(IEnumerable<string> texts, string rawTerm)
    {
        var variants = ExpandTermVariants(rawTerm);
        if (variants.Count == 0)
        {
            return false;
        }

        foreach (var rawText in texts)
        {
            if (string.IsNullOrWhiteSpace(rawText))
            {
                continue;
            }

            var normalizedText = Normalize(rawText);
            var words = normalizedText.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            foreach (var variant in variants)
            {
                if (variant.Length <= 3)
                {
                    // Short words (e.g. "лук", "рис", "нут", "соя") require whole-word or prefix match
                    if (words.Any(w => w.Equals(variant, StringComparison.Ordinal) || w.StartsWith(variant, StringComparison.Ordinal)))
                    {
                        return true;
                    }
                }
                else if (normalizedText.Contains(variant, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static HashSet<string> ExpandTermVariants(string rawTerm)
    {
        var normalized = Normalize(rawTerm);
        var variants = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return variants;
        }

        variants.Add(normalized);

        // Add stem (strip common RU/EN endings for words >= 5 chars)
        var stem = GetStem(normalized);
        if (stem.Length >= 4)
        {
            variants.Add(stem);
        }

        foreach (var group in SynonymGroups)
        {
            if (group.Any(g => g == normalized || (stem.Length >= 4 && g.StartsWith(stem, StringComparison.Ordinal)) || (g.Length >= 4 && normalized.StartsWith(g, StringComparison.Ordinal))))
            {
                foreach (var syn in group)
                {
                    variants.Add(syn);
                }
            }
        }

        return variants;
    }

    private static string Normalize(string input)
        => input.Trim().ToLowerInvariant().Replace('ё', 'е');

    private static string GetStem(string word)
    {
        if (word.Length < 5 || word.Contains(' '))
        {
            return word;
        }

        string[] suffixes = ["ами", "ями", "ого", "его", "ому", "ему", "ыми", "ими", "ов", "ев", "ий", "ый", "ая", "ое", "ые", "ие", "а", "я", "у", "ю", "ы", "и", "е", "о", "es", "s"];
        foreach (var suffix in suffixes)
        {
            if (word.EndsWith(suffix, StringComparison.Ordinal) && word.Length - suffix.Length >= 4)
            {
                return word[..^suffix.Length];
            }
        }

        return word;
    }
}
