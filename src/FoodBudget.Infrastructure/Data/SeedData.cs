using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoodBudget.Infrastructure.Data;

/// <summary>
/// Idempotent seed catalog containing bilingual products and 60 original Full Cooking RU/EN recipes.
/// Nutrition values are approximate reference data (USDA FoodData Central).
/// No fabricated prices are seeded; prices come from user input or imported official reference CSVs.
/// </summary>
public static class SeedData
{
    public static async Task EnsureSeededAsync(ApplicationDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Recipes.AnyAsync(r => r.UserId == null, cancellationToken))
        {
            return;
        }

        const string usdaApprox = "USDA FoodData Central (approx.)";

        Product P(
            string en, string ru, ProductType type, ProductCategory cat,
            decimal pkgSize, string unit, decimal kcal, decimal p, decimal f, decimal c, decimal fib,
            bool veg, bool vegan, params Allergen[] allergens) => new()
        {
            Id = Guid.NewGuid(),
            UserId = null,
            NameEn = en,
            NameRu = ru,
            ProductType = type,
            Category = cat,
            PackageSize = pkgSize,
            Unit = unit,
            CaloriesPer100g = kcal,
            ProteinPer100g = p,
            FatPer100g = f,
            CarbsPer100g = c,
            FiberPer100g = fib,
            IsLabelData = false,
            NutritionSource = usdaApprox,
            PackagePrice = null,
            Currency = null,
            PriceSource = null,
            PriceLastUpdated = null,
            Allergens = allergens.ToList(),
            IsVegetarian = veg,
            IsVegan = vegan
        };

        var oats = P("Rolled oats", "Овсяные хлопья", ProductType.RawIngredient, ProductCategory.GrainsPasta, 500m, "g", 379m, 13.2m, 6.5m, 67.7m, 10.1m, true, true, Allergen.Gluten);
        var milk = P("Milk 2%", "Молоко 2%", ProductType.RawIngredient, ProductCategory.Dairy, 1000m, "g", 50m, 3.3m, 2.0m, 4.8m, 0m, true, false, Allergen.Milk);
        var eggs = P("Chicken eggs", "Куриные яйца", ProductType.RawIngredient, ProductCategory.Dairy, 600m, "g", 143m, 12.6m, 9.5m, 0.7m, 0m, true, false, Allergen.Eggs);
        var chicken = P("Chicken breast", "Куриное филе", ProductType.RawIngredient, ProductCategory.MeatPoultry, 500m, "g", 165m, 31.0m, 3.6m, 0m, 0m, false, false);
        var turkey = P("Ground turkey", "Фарш из индейки", ProductType.RawIngredient, ProductCategory.MeatPoultry, 500m, "g", 149m, 20.0m, 7.5m, 0m, 0m, false, false);
        var beef = P("Lean ground beef", "Говяжий фарш", ProductType.RawIngredient, ProductCategory.MeatPoultry, 500m, "g", 215m, 20.0m, 14.5m, 0m, 0m, false, false);
        var pork = P("Pork loin", "Свиная вырезка", ProductType.RawIngredient, ProductCategory.MeatPoultry, 500m, "g", 143m, 21.0m, 6.0m, 0m, 0m, false, false);
        var salmon = P("Salmon fillet", "Филе лосося", ProductType.RawIngredient, ProductCategory.FishSeafood, 300m, "g", 208m, 20.4m, 13.4m, 0m, 0m, false, false, Allergen.Fish);
        var tuna = P("Canned tuna in water", "Тунец консервированный", ProductType.PackagedFood, ProductCategory.FishSeafood, 170m, "g", 116m, 25.5m, 0.8m, 0m, 0m, false, false, Allergen.Fish);
        var rice = P("White rice", "Рис белый", ProductType.RawIngredient, ProductCategory.GrainsPasta, 1000m, "g", 360m, 7.1m, 0.7m, 79.0m, 1.3m, true, true);
        var buckwheat = P("Buckwheat groats", "Гречневая крупа", ProductType.RawIngredient, ProductCategory.GrainsPasta, 400m, "g", 343m, 13.3m, 3.4m, 71.5m, 10.0m, true, true);
        var pasta = P("Durum wheat pasta", "Макароны из твёрдых сортов", ProductType.RawIngredient, ProductCategory.GrainsPasta, 500m, "g", 359m, 12.5m, 1.5m, 72.0m, 3.2m, true, true, Allergen.Gluten);
        var bread = P("Whole grain bread", "Цельнозерновой хлеб", ProductType.PackagedFood, ProductCategory.Bakery, 500m, "g", 247m, 9.0m, 3.4m, 43.0m, 6.8m, true, true, Allergen.Gluten);
        var tortilla = P("Wheat tortillas", "Пшеничные тортильи", ProductType.PackagedFood, ProductCategory.Bakery, 360m, "g", 312m, 8.2m, 7.5m, 51.0m, 3.0m, true, true, Allergen.Gluten);
        var potato = P("Potatoes", "Картофель", ProductType.RawIngredient, ProductCategory.Vegetables, 1000m, "g", 77m, 2.0m, 0.1m, 17.5m, 2.2m, true, true);
        var tomato = P("Tomatoes", "Помидоры", ProductType.RawIngredient, ProductCategory.Vegetables, 500m, "g", 18m, 0.9m, 0.2m, 3.9m, 1.2m, true, true);
        var cucumber = P("Cucumbers", "Огурцы", ProductType.RawIngredient, ProductCategory.Vegetables, 500m, "g", 15m, 0.7m, 0.1m, 3.6m, 0.5m, true, true);
        var onion = P("Yellow onions", "Репчатый лук", ProductType.RawIngredient, ProductCategory.Vegetables, 1000m, "g", 40m, 1.1m, 0.1m, 9.3m, 1.7m, true, true);
        var carrot = P("Carrots", "Морковь", ProductType.RawIngredient, ProductCategory.Vegetables, 1000m, "g", 41m, 0.9m, 0.2m, 9.6m, 2.8m, true, true);
        var broccoli = P("Broccoli", "Брокколи", ProductType.RawIngredient, ProductCategory.Vegetables, 500m, "g", 34m, 2.8m, 0.4m, 6.6m, 2.6m, true, true);
        var bellPepper = P("Bell pepper", "Болгарский перец", ProductType.RawIngredient, ProductCategory.Vegetables, 500m, "g", 31m, 1.0m, 0.3m, 6.0m, 2.1m, true, true);
        var mushrooms = P("Champignon mushrooms", "Шампиньоны", ProductType.RawIngredient, ProductCategory.Vegetables, 400m, "g", 22m, 3.1m, 0.3m, 3.3m, 1.0m, true, true);
        var cabbage = P("White cabbage", "Белокочанная капуста", ProductType.RawIngredient, ProductCategory.Vegetables, 1000m, "g", 25m, 1.3m, 0.1m, 5.8m, 2.5m, true, true);
        var beetroot = P("Beetroot", "Свёкла", ProductType.RawIngredient, ProductCategory.Vegetables, 500m, "g", 43m, 1.6m, 0.2m, 9.6m, 2.8m, true, true);
        var zucchini = P("Zucchini", "Кабачок", ProductType.RawIngredient, ProductCategory.Vegetables, 500m, "g", 17m, 1.2m, 0.3m, 3.1m, 1.0m, true, true);
        var spinach = P("Fresh spinach", "Шпинат", ProductType.RawIngredient, ProductCategory.Vegetables, 200m, "g", 23m, 2.9m, 0.4m, 3.6m, 2.2m, true, true);
        var garlic = P("Garlic", "Чеснок", ProductType.RawIngredient, ProductCategory.Vegetables, 100m, "g", 149m, 6.4m, 0.5m, 33.1m, 2.1m, true, true);
        var corn = P("Sweet corn", "Сладкая кукуруза", ProductType.PackagedFood, ProductCategory.Vegetables, 340m, "g", 86m, 3.2m, 1.2m, 19.0m, 2.7m, true, true);
        var banana = P("Bananas", "Бананы", ProductType.RawIngredient, ProductCategory.Fruits, 1000m, "g", 89m, 1.1m, 0.3m, 22.8m, 2.6m, true, true);
        var apple = P("Apples", "Яблоки", ProductType.RawIngredient, ProductCategory.Fruits, 1000m, "g", 52m, 0.3m, 0.2m, 13.8m, 2.4m, true, true);
        var redGrapes = P("Red grapes", "Красный виноград", ProductType.RawIngredient, ProductCategory.Fruits, 500m, "g", 69m, 0.7m, 0.2m, 18.1m, 0.9m, true, true);
        var pear = P("Pears", "Груши", ProductType.RawIngredient, ProductCategory.Fruits, 500m, "g", 57m, 0.4m, 0.1m, 15.2m, 3.1m, true, true);
        var yogurt = P("Greek yogurt", "Греческий йогурт", ProductType.PackagedFood, ProductCategory.Dairy, 400m, "g", 97m, 9.0m, 5.0m, 3.9m, 0m, true, false, Allergen.Milk);
        var sourCream = P("Sour cream 12%", "Сметана 12%", ProductType.PackagedFood, ProductCategory.Dairy, 330m, "g", 136m, 2.8m, 12.0m, 4.0m, 0m, true, false, Allergen.Milk);
        var cottageCheese = P("Cottage cheese (Tvorog)", "Творог 5%", ProductType.PackagedFood, ProductCategory.Dairy, 250m, "g", 121m, 17.0m, 5.0m, 2.0m, 0m, true, false, Allergen.Milk);
        var cheese = P("Gouda cheese", "Сыр Гауда", ProductType.PackagedFood, ProductCategory.Dairy, 250m, "g", 356m, 24.9m, 27.4m, 2.2m, 0m, true, false, Allergen.Milk);
        var lentils = P("Red lentils", "Красная чечевица", ProductType.RawIngredient, ProductCategory.LegumesNuts, 500m, "g", 352m, 24.6m, 1.1m, 60.1m, 10.8m, true, true);
        var chickpeas = P("Canned chickpeas", "Нут консервированный", ProductType.PackagedFood, ProductCategory.LegumesNuts, 400m, "g", 119m, 6.3m, 2.1m, 18.3m, 5.4m, true, true);
        var blackBeans = P("Black beans", "Чёрная фасоль", ProductType.PackagedFood, ProductCategory.LegumesNuts, 400m, "g", 132m, 8.9m, 0.5m, 23.7m, 8.7m, true, true);
        var peanutButter = P("Peanut butter", "Арахисовая паста", ProductType.PackagedFood, ProductCategory.LegumesNuts, 500m, "g", 588m, 25.0m, 50.0m, 20.0m, 6.0m, true, true, Allergen.Peanuts);
        var oliveOil = P("Olive oil", "Оливковое масло", ProductType.RawIngredient, ProductCategory.OilsCondiments, 500m, "g", 884m, 0m, 100m, 0m, 0m, true, true);
        var tomatoSauce = P("Tomato passata", "Томатный соус", ProductType.PackagedFood, ProductCategory.OilsCondiments, 500m, "g", 35m, 1.5m, 0.2m, 6.5m, 1.5m, true, true);
        var soySauce = P("Soy sauce", "Соевый соус", ProductType.PackagedFood, ProductCategory.OilsCondiments, 250m, "g", 53m, 8.1m, 0.6m, 4.9m, 0.8m, true, true, Allergen.Soy, Allergen.Gluten);
        var frozenVegMix = P("Frozen vegetable mix", "Замороженная овощная смесь", ProductType.RawIngredient, ProductCategory.Frozen, 450m, "g", 42m, 2.1m, 0.3m, 7.5m, 3.0m, true, true);

        var products = new[]
        {
            oats, milk, eggs, chicken, turkey, beef, pork, salmon, tuna, rice, buckwheat,
            pasta, bread, tortilla, potato, tomato, cucumber, onion, carrot, broccoli, bellPepper,
            mushrooms, cabbage, beetroot, zucchini, spinach, garlic, corn,
            banana, apple, redGrapes, pear, yogurt, sourCream, cottageCheese, cheese,
            lentils, chickpeas, blackBeans, peanutButter, oliveOil, tomatoSauce, soySauce, frozenVegMix
        };

        dbContext.Products.AddRange(products);

        Recipe R(
            string nameEn, string nameRu,
            string descEn, string descRu,
            string instrEn, string instrRu,
            RecipeCategory cat,
            string cuisineEn, string cuisineRu,
            int timeMin, int servings,
            params (Product Prod, decimal Grams)[] items)
        {
            var recipe = new Recipe
            {
                Id = Guid.NewGuid(),
                UserId = null,
                NameEn = nameEn,
                NameRu = nameRu,
                DescriptionEn = descEn,
                DescriptionRu = descRu,
                InstructionsEn = instrEn,
                InstructionsRu = instrRu,
                Category = cat,
                RecipeType = RecipeType.FullCooking,
                CuisineEn = cuisineEn,
                CuisineRu = cuisineRu,
                CookingTimeMinutes = timeMin,
                BaseServings = servings,
                IsVegetarian = items.All(i => i.Prod.IsVegetarian),
                IsVegan = items.All(i => i.Prod.IsVegan),
                Allergens = items.SelectMany(i => i.Prod.Allergens).Distinct().ToList()
            };

            foreach (var (prod, grams) in items)
            {
                recipe.Ingredients.Add(new RecipeIngredient
                {
                    Id = Guid.NewGuid(),
                    RecipeId = recipe.Id,
                    ProductId = prod.Id,
                    Grams = grams,
                    DisplayQuantity = grams,
                    DisplayUnit = "g"
                });
            }

            return recipe;
        }

        // 60 original Full Cooking RU/EN recipes
        var recipes = new[]
        {
            R("Banana Milk Oatmeal", "Овсянка с бананом и молоком",
              "Warm comforting oats topped with sliced banana.", "Тёплая сытная овсянка с нарезанным бананом.",
              "Simmer oats in milk for 5 minutes, top with sliced banana.", "Варите хлопья в молоке 5 минут, добавьте нарезанный банан.",
              RecipeCategory.Breakfast, "International", "Интернациональная", 8, 1,
              (oats, 60), (milk, 200), (banana, 100)),

            R("Peanut Butter Oat Bowl", "Овсянка с арахисовой пастой и яблоком",
              "High-energy breakfast bowl.", "Сытный завтрак с арахисовой пастой.",
              "Cook oats in water, stir in peanut butter and diced apple.", "Сварите овсянку на воде, вмешайте пасту и кусочки яблока.",
              RecipeCategory.Breakfast, "American", "Американская", 8, 1,
              (oats, 60), (peanutButter, 20), (apple, 120)),

            R("Tomato & Cheese Omelette", "Омлет с помидорами и сыром",
              "Quick protein-rich breakfast omelette.", "Быстрый белковый омлет на сковороде.",
              "Whisk eggs with milk, pour into oiled pan, add tomato and cheese.", "Взбейте яйца с молоком, вылейте на сковороду, добавьте томаты и сыр.",
              RecipeCategory.Breakfast, "French", "Французская", 10, 1,
              (eggs, 150), (milk, 40), (tomato, 80), (cheese, 25), (oliveOil, 5)),

            R("Cottage Cheese with Banana", "Творог с греческим йогуртом и бананом",
              "High-protein breakfast bowl.", "Белковый завтрак с творогом и бананом.",
              "Mix cottage cheese with yogurt and top with sliced banana.", "Смешайте творог с йогуртом и добавьте ломтики банана.",
              RecipeCategory.Breakfast, "Eastern European", "Восточноевропейская", 4, 1,
              (cottageCheese, 150), (yogurt, 60), (banana, 100)),

            R("Crispy Egg & Cheese Toast", "Тосты с яйцом и сыром",
              "Toasted bread with fried egg and melted cheese.", "Хрустящие тосты с глазуньей и расплавленным сыром.",
              "Toast bread, fry eggs in oil, assemble with cheese and cucumber.", "Подсушите хлеб, пожарьте яйца, выложите с сыром и огурцом.",
              RecipeCategory.Breakfast, "International", "Интернациональная", 10, 1,
              (bread, 80), (eggs, 110), (cheese, 30), (cucumber, 60), (oliveOil, 5)),

            R("Greek Yogurt Apple Bowl", "Греческий йогурт с яблоком и хлопьями",
              "Fresh creamy bowl.", "Лёгкий и быстрый завтрак с яблоком.",
              "Combine yogurt, diced apple, and rolled oats.", "Смешайте йогурт, нарезанное яблоко и овсяные хлопья.",
              RecipeCategory.Breakfast, "Mediterranean", "Средиземноморская", 5, 1,
              (yogurt, 180), (apple, 120), (oats, 30)),

            R("Cottage Cheese Pancakes (Syrniki)", "Домашние сырники из творога",
              "Golden pan-fried curd pancakes.", "Нежные домашние сырники с яйцом.",
              "Mix cottage cheese, egg, and oats; form patties and pan-fry in oil.", "Смешайте творог, яйцо и перемолотые хлопья, обжарьте с двух сторон.",
              RecipeCategory.Breakfast, "Eastern European", "Восточноевропейская", 18, 2,
              (cottageCheese, 250), (eggs, 55), (oats, 40), (oliveOil, 10)),

            R("Spinach & Mushroom Scramble", "Яичница со шпинатом и шампиньонами",
              "Savory green breakfast scramble.", "Сытный завтрак со шпинатом и грибами.",
              "Sauté sliced mushrooms and spinach in oil, pour in whisked eggs and stir.", "Обжарьте шампиньоны и шпинат, влейте взбитые яйца и перемешайте.",
              RecipeCategory.Breakfast, "European", "Европейская", 12, 1,
              (eggs, 150), (mushrooms, 100), (spinach, 60), (oliveOil, 8)),

            R("Pear & Buckwheat Porridge", "Гречневая каша на молоке с грушей",
              "Warm buckwheat porridge topped with diced pear.", "Тёплая гречневая каша с сочной грушей.",
              "Simmer buckwheat in milk for 12 minutes, top with sliced pear.", "Варите гречку в молоке 12 минут, добавьте нарезанную грушу.",
              RecipeCategory.Breakfast, "Eastern European", "Восточноевропейская", 15, 1,
              (buckwheat, 70), (milk, 200), (pear, 120)),

            R("Yogurt Oat & Grape Parfait", "Йогурт с овсянкой и красным виноградом",
              "Layered breakfast with oats, yogurt, and sweet red grapes.", "Слоёный завтрак с йогуртом, хлопьями и красным виноградом.",
              "Layer Greek yogurt, rolled oats, and halved red grapes.", "Выложите слоями греческий йогурт, овсяные хлопья и половинки красного винограда.",
              RecipeCategory.Breakfast, "Mediterranean", "Средиземноморская", 5, 1,
              (yogurt, 180), (oats, 40), (redGrapes, 100)),

            R("Shakshuka Skillet Eggs", "Шакшука в томатном соусе",
              "Eggs poached in spiced tomato and pepper sauce.", "Яйца, томлёные в пряном томатном соусе с перцем.",
              "Sauté onion, garlic, and bell pepper, add passata, crack eggs on top and cover.", "Обжарьте лук, чеснок и перец, влейте томатный соус, вбейте яйца и накройте крышкой.",
              RecipeCategory.Breakfast, "Middle Eastern", "Ближневосточная", 18, 2,
              (eggs, 220), (tomatoSauce, 250), (bellPepper, 100), (onion, 70), (garlic, 6), (oliveOil, 10)),

            R("Banana Egg Pancakes", "Банановые оладьи с яйцом",
              "Fluffy 3-ingredient homemade pancakes.", "Нежные домашние оладьи из банана, яиц и овсянки.",
              "Mash banana with eggs and oats, pan-fry small pancakes in olive oil.", "Разомните банан с яйцами и хлопьями, обжарьте небольшие оладьи на масле.",
              RecipeCategory.Breakfast, "American", "Американская", 12, 1,
              (banana, 120), (eggs, 110), (oats, 40), (oliveOil, 6)),

            R("Chicken & Rice Skillet", "Курица с рисом и овощами",
              "Balanced everyday lunch with tender chicken breast.", "Сбалансированный обед с куриным филе и рисом.",
              "Boil rice. Sauté diced chicken, onion, and carrot, then combine.", "Отварите рис. Обжарьте курицу с луком и морковью, соедините.",
              RecipeCategory.Lunch, "International", "Интернациональная", 25, 2,
              (chicken, 300), (rice, 150), (onion, 80), (carrot, 80), (oliveOil, 10)),

            R("Buckwheat with Turkey", "Гречка с индейкой и луком",
              "Hearty comfort bowl rich in protein.", "Сытная гречка с фаршем из индейки.",
              "Cook buckwheat. Brown turkey with onion and carrot, mix together.", "Сварите гречку. Обжарьте индейку с луком и морковью и смешайте.",
              RecipeCategory.Lunch, "Eastern European", "Восточноевропейская", 25, 2,
              (buckwheat, 160), (turkey, 300), (onion, 80), (carrot, 80), (oliveOil, 10)),

            R("Chickpea Rice Pilaf", "Плов с нутом и морковью",
              "Fragrant plant-based rice dish.", "Ароматный рис с нутом и овощами.",
              "Sauté onion and carrot, add rice, chickpeas, and water, simmer 18 min.", "Обжарьте лук и морковь, добавьте рис, нут и воду, тушите 18 мин.",
              RecipeCategory.Lunch, "Middle Eastern", "Ближневосточная", 25, 2,
              (rice, 160), (chickpeas, 200), (carrot, 100), (onion, 70), (oliveOil, 12)),

            R("Buckwheat & Veggie Bowl", "Гречка с брокколи и сладким перцем",
              "Simple buckwheat with bell pepper and broccoli.", "Гречка с брокколи и сладким перцем на масле.",
              "Cook buckwheat, sauté broccoli and bell pepper in olive oil, combine.", "Сварите гречку, обжарьте брокколи и перец на масле, соедините.",
              RecipeCategory.Lunch, "Eastern European", "Восточноевропейская", 20, 2,
              (buckwheat, 160), (broccoli, 200), (bellPepper, 120), (oliveOil, 10)),

            R("Pork & Cabbage Braise (Bigos-style)", "Тушёная капуста со свининой",
              "Traditional Polish-inspired braised cabbage with pork loin.", "Домашняя тушёная капуста со свиной вырезкой и морковью.",
              "Brown diced pork with onion and carrot, add shredded cabbage and tomato passata, simmer 30 min.", "Обжарьте свинину с луком и морковью, добавьте капусту и томатный соус, тушите 30 мин.",
              RecipeCategory.Lunch, "Polish", "Польская", 35, 3,
              (pork, 320), (cabbage, 500), (carrot, 100), (onion, 80), (tomatoSauce, 120), (oliveOil, 10)),

            R("Mushroom & Buckwheat Risotto", "Гречка с шампиньонами и сметаной",
              "Creamy savory buckwheat with mushrooms.", "Ароматная гречка с жареными шампиньонами и сметаной.",
              "Cook buckwheat. Sauté mushrooms and onion with garlic, stir in sour cream and buckwheat.", "Сварите гречку. Обжарьте грибы с луком и чесноком, добавьте сметану и гречку.",
              RecipeCategory.Lunch, "Polish", "Польская", 25, 2,
              (buckwheat, 160), (mushrooms, 250), (onion, 80), (garlic, 6), (sourCream, 60), (oliveOil, 10)),

            R("Mexican Black Bean Rice Bowl", "Мексиканский боул с фасолью и кукурузой",
              "Colorful rice bowl with black beans, corn, and bell pepper.", "Яркий боул с рисом, чёрной фасолью, кукурузой и перцем.",
              "Boil rice. Warm black beans, corn, and diced bell pepper with tomato sauce.", "Отварите рис. Прогрейте фасоль, кукурузу и перец с томатным соусом.",
              RecipeCategory.Lunch, "Mexican", "Мексиканская", 20, 2,
              (rice, 150), (blackBeans, 220), (corn, 150), (bellPepper, 100), (tomatoSauce, 100), (oliveOil, 8)),

            R("Tuna & Rice Teriyaki Bowl", "Рис с тунцом, огурцом и соевым соусом",
              "Quick Asian-style rice bowl with tuna.", "Лёгкий боул с рисом, тунцом и свежим огурцом.",
              "Cook rice, top with canned tuna, sliced cucumber, and soy sauce.", "Сварите рис, выложите тунца, нарезанный огурец и полейте соевым соусом.",
              RecipeCategory.Lunch, "Asian", "Азиатская", 18, 2,
              (rice, 160), (tuna, 170), (cucumber, 140), (soySauce, 20), (oliveOil, 6)),

            R("Classic Tomato Pasta", "Паста в томатном соусе с сыром",
              "Affordable pasta dinner with rich tomato passata.", "Быстрая и недорогая паста с томатным соусом.",
              "Boil pasta. Simmer onion in olive oil, add passata, toss with pasta and cheese.", "Отварите пасту. Обжарьте лук, добавьте томатный соус, смешайте с сыром.",
              RecipeCategory.Dinner, "Italian", "Итальянская", 20, 2,
              (pasta, 180), (tomatoSauce, 250), (onion, 70), (cheese, 40), (oliveOil, 10)),

            R("Beef Bolognese Pasta", "Паста Болоньезе с говяжьим фаршем",
              "Rich meat sauce over durum pasta.", "Классическая паста с мясным томатным соусом.",
              "Brown beef with onion and carrot, simmer in tomato sauce, serve over pasta.", "Обжарьте фарш с луком и морковью, тушите в соусе, подавайте с пастой.",
              RecipeCategory.Dinner, "Italian", "Итальянская", 30, 2,
              (pasta, 180), (beef, 280), (tomatoSauce, 250), (onion, 70), (carrot, 60), (oliveOil, 10)),

            R("Baked Salmon & Potatoes", "Запечённый лосось с картофелем и брокколи",
              "Omega-3 rich oven dinner.", "Полезный ужин в духовке с лососем и овощами.",
              "Roast potato wedges 20 min, add salmon and broccoli for 15 min more.", "Запекайте дольки картофеля 20 мин, добавьте лосось и брокколи ещё на 15 мин.",
              RecipeCategory.Dinner, "Nordic", "Скандинавская", 35, 2,
              (salmon, 260), (potato, 400), (broccoli, 200), (oliveOil, 12)),

            R("Red Lentil Vegetable Curry", "Овощное рагу с красной чечевицей",
              "Budget-friendly protein meal.", "Сытное блюдо из красной чечевицы.",
              "Simmer lentils with tomato sauce, onion, carrot, and bell pepper for 20 min.", "Тушите чечевицу с томатным соусом, луком, морковью и перцем 20 мин.",
              RecipeCategory.Dinner, "Indian", "Индийская", 25, 2,
              (lentils, 180), (tomatoSauce, 200), (onion, 80), (carrot, 80), (bellPepper, 100), (oliveOil, 10)),

            R("Chicken Broccoli Stir-Fry", "Курица с брокколи в соевом соусе",
              "Fast pan-seared chicken with crisp vegetables.", "Быстрое блюдо на сковороде с соевым соусом.",
              "Stir-fry chicken strips with broccoli and pepper, glaze with soy sauce, serve with rice.", "Обжарьте курицу с брокколи и перцем, добавьте соевый соус, подавайте с рисом.",
              RecipeCategory.Dinner, "Asian", "Азиатская", 20, 2,
              (chicken, 280), (broccoli, 200), (bellPepper, 100), (soySauce, 25), (rice, 140), (oliveOil, 10)),

            R("Turkey & Veggie Mix Skillet", "Индейка с овощной смесью",
              "One-pan 15-minute dinner.", "Быстрая сковорода с индейкой и овощами.",
              "Brown ground turkey, add vegetable mix and soy sauce, cook 10 min.", "Обжарьте фарш из индейки, добавьте овощную смесь и соевый соус, тушите 10 мин.",
              RecipeCategory.Dinner, "International", "Интернациональная", 15, 2,
              (turkey, 300), (frozenVegMix, 350), (soySauce, 20), (oliveOil, 8)),

            R("Pan-Fried Potatoes & Eggs", "Жареный картофель с яйцом и луком",
              "Classic budget-friendly comfort dinner.", "Бюджетный домашний ужин из картофеля и яиц.",
              "Fry sliced potatoes and onion until tender, crack eggs on top and cover.", "Обжарьте картофель с луком до готовности, вбейте яйца и накройте крышкой.",
              RecipeCategory.Dinner, "Eastern European", "Восточноевропейская", 25, 2,
              (potato, 450), (onion, 80), (eggs, 150), (oliveOil, 15)),

            R("Beef & Potato Skillet", "Говяжий фарш с картофелем и перцем",
              "Hearty one-pan family dinner.", "Сытный ужин на одной сковороде для всей семьи.",
              "Brown beef with onion, add diced potato and bell pepper, cover and cook 20 min.", "Обжарьте фарш с луком, добавьте картофель и перец, тушите 20 мин.",
              RecipeCategory.Dinner, "International", "Интернациональная", 30, 3,
              (beef, 350), (potato, 450), (bellPepper, 120), (onion, 80), (oliveOil, 10)),

            R("Pork & Potato Oven Bake", "Запечённая свинина с картофелем и чесноком",
              "Simple oven-roasted pork loin with crispy potatoes.", "Свиная вырезка, запечённая с картофелем и чесноком.",
              "Toss sliced potato, pork, and garlic with olive oil and bake 35 min at 200°C.", "Смешайте картофель, свинину и чеснок с маслом, запекайте 35 мин при 200°C.",
              RecipeCategory.Dinner, "Polish", "Польская", 40, 3,
              (pork, 400), (potato, 500), (garlic, 10), (onion, 80), (oliveOil, 15)),

            R("Creamy Spinach & Chicken Pasta", "Паста с курицей и шпинатом",
              "Quick pasta tossed with chicken breast, garlic, and spinach.", "Сливочная паста с куриным филе, чесноком и шпинатом.",
              "Boil pasta. Sauté chicken and garlic, wilt spinach, stir in sour cream and pasta.", "Отварите пасту. Обжарьте курицу с чесноком, добавьте шпинат, сметану и пасту.",
              RecipeCategory.Dinner, "Italian", "Итальянская", 22, 2,
              (pasta, 180), (chicken, 250), (spinach, 100), (sourCream, 80), (garlic, 6), (oliveOil, 10)),

            R("Stuffed Zucchini Boats with Turkey", "Кабачки с индейкой и сыром в духовке",
              "Baked zucchini halves filled with seasoned ground turkey.", "Запечённые лодочки из кабачка с фаршем из индейки и сыром.",
              "Hollow zucchini, fill with browned turkey and tomato passata, top with cheese and bake 25 min.", "Заполните половинки кабачка обжаренной индейкой с томатом, посыпьте сыром и запекайте 25 мин.",
              RecipeCategory.Dinner, "Mediterranean", "Средиземноморская", 35, 2,
              (zucchini, 400), (turkey, 280), (tomatoSauce, 100), (cheese, 50), (oliveOil, 8)),

            R("Mushroom & Cheese Pasta", "Паста с шампиньонами в сметанном соусе",
              "Creamy meatless mushroom pasta.", "Ароматная паста с шампиньонами и сыром.",
              "Boil pasta. Sauté mushrooms, onion, and garlic, add sour cream and cheese.", "Отварите пасту. Обжарьте грибы с луком и чесноком, добавьте сметану и сыр.",
              RecipeCategory.Dinner, "Italian", "Итальянская", 20, 2,
              (pasta, 180), (mushrooms, 250), (onion, 70), (sourCream, 80), (cheese, 40), (oliveOil, 10)),

            R("Pork Stir-Fry with Zucchini", "Свинина с кабачком и перцем в соевом соусе",
              "Quick wok-style pork and crisp vegetables.", "Быстрая обжарка свинины с кабачком и болгарским перцем.",
              "Stir-fry sliced pork, zucchini, and bell pepper, glaze with soy sauce, serve with rice.", "Обжарьте свинину с кабачком и перцем, добавьте соевый соус и подавайте с рисом.",
              RecipeCategory.Dinner, "Asian", "Азиатская", 22, 2,
              (pork, 280), (zucchini, 220), (bellPepper, 120), (soySauce, 25), (rice, 140), (oliveOil, 10)),

            R("Salmon & Spinach Rice", "Лосось с рисом и шпинатом",
              "Light pan-seared salmon over garlicky spinach rice.", "Нежный лосось на подушке из риса со шпинатом.",
              "Cook rice. Pan-sear salmon, wilt spinach with garlic in the pan, serve together.", "Сварите рис. Обжарьте лосось, припустите шпинат с чесноком и подавайте вместе.",
              RecipeCategory.Dinner, "Nordic", "Скандинавская", 22, 2,
              (salmon, 240), (rice, 140), (spinach, 120), (garlic, 6), (oliveOil, 10)),

            R("Chickpea & Spinach Tomato Stew", "Тушёный нут со шпинатом в томате",
              "Hearty 15-minute plant-based stew.", "Сытное овощное рагу из нута со шпинатом.",
              "Sauté onion and garlic, add chickpeas, passata, and spinach, simmer 10 min.", "Обжарьте лук и чеснок, добавьте нут, томатный соус и шпинат, тушите 10 мин.",
              RecipeCategory.Dinner, "Mediterranean", "Средиземноморская", 18, 2,
              (chickpeas, 320), (tomatoSauce, 220), (spinach, 100), (onion, 70), (garlic, 6), (oliveOil, 10)),

            R("Beetroot & Beef Skillet", "Тушёная говядина со свёклой и картофелем",
              "Warm Eastern European root-vegetable skillet.", "Сытное блюдо из говядины со свёклой и картофелем.",
              "Brown beef with onion, add grated beetroot and diced potato, simmer 25 min.", "Обжарьте говядину с луком, добавьте натёртую свёклу и картофель, тушите 25 мин.",
              RecipeCategory.Dinner, "Ukrainian", "Украинская", 35, 3,
              (beef, 300), (beetroot, 250), (potato, 350), (onion, 80), (oliveOil, 10)),

            R("Tuna & Chickpea Salad", "Салат с тунцом и нутом",
              "High-protein salad.", "Белковый салат с тунцом и свежими овощами.",
              "Drain tuna and chickpeas, toss with diced tomato, cucumber, and olive oil.", "Слейте жидкость с тунца и нута, смешайте с томатами, огурцом и маслом.",
              RecipeCategory.Salad, "Mediterranean", "Средиземноморская", 7, 2,
              (tuna, 170), (chickpeas, 200), (tomato, 150), (cucumber, 150), (oliveOil, 12)),

            R("Fresh Garden Vegetable Salad", "Свежий овощной салат с сыром",
              "Crisp everyday salad with tomatoes, cucumber, and Gouda.", "Лёгкий повседневный салат со свежими овощами.",
              "Chop tomatoes, cucumber, bell pepper, add cubed cheese and olive oil.", "Нарежьте томаты, огурец и перец, добавьте сыр и заправьте маслом.",
              RecipeCategory.Salad, "Mediterranean", "Средиземноморская", 7, 2,
              (tomato, 200), (cucumber, 200), (bellPepper, 120), (cheese, 60), (oliveOil, 12)),

            R("Grape & Spinach Salad with Cheese", "Салат со шпинатом, сыром и красным виноградом",
              "Fresh sweet-and-savory salad with spinach, Gouda, and red grapes.", "Свежий салат из шпината, сыра Гауда и сладкого красного винограда.",
              "Toss fresh spinach with halved red grapes, cubed Gouda, and olive oil.", "Смешайте листья шпината с половинками красного винограда, кубиками сыра и маслом.",
              RecipeCategory.Salad, "French", "Французская", 6, 2,
              (spinach, 120), (redGrapes, 150), (cheese, 60), (oliveOil, 10)),

            R("Cabbage & Carrot Slaw", "Витаминный салат из капусты и моркови",
              "Ultra-budget crisp cabbage slaw.", "Бюджетный хрустящий салат из свежей капусты и моркови.",
              "Shred cabbage, grate carrot, toss with olive oil and a pinch of salt.", "Тонко нашинкуйте капусту, натрите морковь и заправьте оливковым маслом.",
              RecipeCategory.Salad, "Eastern European", "Восточноевропейская", 8, 2,
              (cabbage, 250), (carrot, 100), (oliveOil, 12)),

            R("Beetroot & Garlic Salad", "Салат из варёной свёклы со сметаной",
              "Classic beetroot salad with garlic and sour cream.", "Классический свекольный салат с чесноком и сметаной.",
              "Boil beetroot until tender, grate, mix with minced garlic and sour cream.", "Отварите свёклу до мягкости, натрите и заправьте чесноком со сметаной.",
              RecipeCategory.Salad, "Eastern European", "Восточноевропейская", 40, 2,
              (beetroot, 300), (garlic, 5), (sourCream, 60)),

            R("Chicken & Corn Salad", "Салат с курицей, кукурузой и огурцом",
              "Satisfying protein lunch salad.", "Сытный салат с отварной курицей, кукурузой и огурцом.",
              "Boil and dice chicken breast, toss with corn, cucumber, and Greek yogurt.", "Отварите и нарежьте курицу, смешайте с кукурузой, огурцом и йогуртом.",
              RecipeCategory.Salad, "International", "Интернациональная", 20, 2,
              (chicken, 220), (corn, 150), (cucumber, 140), (yogurt, 70)),

            R("Chicken & Potato Soup", "Куриный суп с картофелем и морковью",
              "Light comforting homemade soup.", "Лёгкий домашний куриный суп.",
              "Simmer chicken, diced potatoes, carrot, and onion in water for 25 minutes.", "Варите курицу с картофелем, морковью и луком 25 минут.",
              RecipeCategory.Soup, "Eastern European", "Восточноевропейская", 30, 3,
              (chicken, 300), (potato, 350), (carrot, 100), (onion, 70), (oliveOil, 8)),

            R("Creamy Lentil Tomato Soup", "Томатный суп с красной чечевицей",
              "Velvety soup packed with fiber.", "Густой томатный суп с чечевицей.",
              "Sauté onion and carrot, add lentils, tomato sauce, and water, simmer 20 min.", "Пассеруйте лук и морковь, добавьте чечевицу, томатный соус и воду, варите 20 мин.",
              RecipeCategory.Soup, "Middle Eastern", "Ближневосточная", 25, 3,
              (lentils, 180), (tomatoSauce, 250), (onion, 80), (carrot, 90), (oliveOil, 10)),

            R("Traditional Beetroot Borscht", "Домашний борщ со свёклой и капустой",
              "Rich beetroot and cabbage soup served with sour cream.", "Наваристый борщ со свёклой, капустой, картофелем и сметаной.",
              "Sauté onion, carrot, and grated beetroot with passata; simmer with potato and cabbage 25 min, serve with sour cream.", "Обжарьте лук, морковь и свёклу с томатом; варите с картофелем и капустой 25 мин, подавайте со сметаной.",
              RecipeCategory.Soup, "Ukrainian", "Украинская", 40, 4,
              (beetroot, 250), (cabbage, 250), (potato, 300), (carrot, 80), (onion, 70), (tomatoSauce, 100), (sourCream, 60), (oliveOil, 10)),

            R("Mushroom & Potato Soup", "Грибной суп с шампиньонами и картофелем",
              "Fragrant forest-style mushroom soup.", "Ароматный суп с шампиньонами, картофелем и сметаной.",
              "Sauté mushrooms and onion, boil with diced potato and carrot 20 min, finish with sour cream.", "Обжарьте грибы с луком, варите с картофелем и морковью 20 мин, заправьте сметаной.",
              RecipeCategory.Soup, "Polish", "Польская", 30, 3,
              (mushrooms, 250), (potato, 300), (carrot, 80), (onion, 70), (sourCream, 60), (oliveOil, 8)),

            R("Black Bean & Corn Soup", "Суп из чёрной фасоли с кукурузой",
              "Hearty Mexican-style bean soup.", "Густой суп из чёрной фасоли, кукурузы и томатов.",
              "Sauté onion, garlic, and bell pepper, add black beans, corn, passata, and water, simmer 15 min.", "Обжарьте лук, чеснок и перец, добавьте фасоль, кукурузу и томатный соус, варите 15 мин.",
              RecipeCategory.Soup, "Mexican", "Мексиканская", 22, 3,
              (blackBeans, 250), (corn, 150), (tomatoSauce, 200), (bellPepper, 100), (onion, 70), (garlic, 5), (oliveOil, 8)),

            R("Broccoli & Cheese Cream Soup", "Крем-суп из брокколи с сыром",
              "Smooth comforting broccoli soup.", "Нежный суп-пюре из брокколи с картофелем и сыром.",
              "Simmer broccoli, potato, and onion in water 15 min, blend with melted cheese.", "Варите брокколи, картофель и лук 15 мин, пюрируйте блендером с сыром.",
              RecipeCategory.Soup, "European", "Европейская", 22, 2,
              (broccoli, 300), (potato, 200), (onion, 60), (cheese, 60), (oliveOil, 8)),

            R("Chicken Tortilla Wrap", "Ролл в тортилье с курицей и овощами",
              "Portable lunch wrap with Greek yogurt dressing.", "Удобная тортилья с курицей, овощами и йогуртом.",
              "Pan-sear chicken strips, wrap in tortilla with tomato, cucumber, and yogurt.", "Обжарьте курицу, заверните в тортилью с томатами, огурцом и йогуртом.",
              RecipeCategory.QuickMeal, "Tex-Mex", "Текс-Мекс", 15, 2,
              (tortilla, 120), (chicken, 220), (tomato, 100), (cucumber, 100), (yogurt, 60), (oliveOil, 5)),

            R("Cheesy Bean Quesadilla", "Кесадилья с нутом и сыром",
              "Crispy skillet tortilla melted with cheese and chickpeas.", "Хрустящая кесадилья с сыром и нутом на сковороде.",
              "Mash chickpeas with tomato sauce, spread on tortilla with cheese, toast both sides.", "Разомните нут с томатным соусом, выложите с сыром на тортилью и обжарьте.",
              RecipeCategory.QuickMeal, "Tex-Mex", "Текс-Мекс", 12, 2,
              (tortilla, 120), (chickpeas, 160), (cheese, 70), (tomatoSauce, 50), (oliveOil, 5)),

            R("Tuna Sandwich Melt", "Горячий бутерброд с тунцом и сыром",
              "Quick budget sandwich for busy days.", "Быстрый сытный сэндвич с тунцом.",
              "Mix tuna with yogurt, spread on bread, top with cheese and toast.", "Смешайте тунца с йогуртом, выложите на хлеб с сыром и подрумяньте.",
              RecipeCategory.QuickMeal, "International", "Интернациональная", 8, 1,
              (bread, 80), (tuna, 85), (yogurt, 25), (cheese, 30)),

            R("Black Bean & Corn Quesadilla", "Кесадилья с чёрной фасолью и кукурузой",
              "Crispy pan-toasted tortilla with beans, corn, and cheese.", "Хрустящая тортилья с чёрной фасолью, кукурузой и сыром.",
              "Fill tortilla with black beans, corn, and cheese, toast in skillet 3 min per side.", "Выложите фасоль, кукурузу и сыр на тортилью и обжарьте с двух сторон по 3 мин.",
              RecipeCategory.QuickMeal, "Mexican", "Мексиканская", 10, 2,
              (tortilla, 120), (blackBeans, 140), (corn, 80), (cheese, 60), (oliveOil, 5)),

            R("Egg & Spinach Tortilla Wrap", "Тёплый ролл с омлетом, шпинатом и сыром",
              "Quick 10-minute breakfast or lunch wrap.", "Быстрый ролл в тортилье с яйцом, шпинатом и сыром.",
              "Scramble eggs with spinach, wrap in warm tortilla with Gouda cheese.", "Приготовьте скрэмбл со шпинатом, заверните в тортилью с сыром.",
              RecipeCategory.QuickMeal, "International", "Интернациональная", 10, 1,
              (tortilla, 60), (eggs, 110), (spinach, 50), (cheese, 25), (oliveOil, 5)),

            R("Garlic Zucchini Fritters", "Кабачковые оладьи со сметаной",
              "Golden pan-fried zucchini fritters.", "Нежные оладьи из кабачков со сметаной.",
              "Grate zucchini, mix with egg and oats, pan-fry fritters and serve with sour cream.", "Натрите кабачок, смешайте с яйцом и овсянкой, обжарьте и подавайте со сметаной.",
              RecipeCategory.QuickMeal, "Eastern European", "Восточноевропейская", 18, 2,
              (zucchini, 350), (eggs, 110), (oats, 50), (sourCream, 60), (oliveOil, 12)),

            R("Potato Pancakes (Placki Ziemniaczane)", "Картофельные драники со сметаной",
              "Crispy Polish-style grated potato pancakes.", "Хрустящие домашние драники со сметаной.",
              "Grate potato and onion, mix with egg, pan-fry until golden and serve with sour cream.", "Натрите картофель и лук, смешайте с яйцом, обжарьте до хрустящей корочки.",
              RecipeCategory.QuickMeal, "Polish", "Польская", 22, 2,
              (potato, 500), (onion, 60), (eggs, 55), (sourCream, 60), (oliveOil, 15)),

            R("Apple Peanut Butter Snack", "Яблочные дольки с арахисовой пастой",
              "Crunchy sweet-and-salty snack.", "Полезный перекус из яблока и арахисовой пасты.",
              "Slice apple and serve with peanut butter for dipping.", "Нарежьте яблоко дольками и подавайте с арахисовой пастой.",
              RecipeCategory.Snack, "American", "Американская", 3, 1,
              (apple, 150), (peanutButter, 25)),

            R("Cucumber & Cottage Cheese Dip", "Огуречные палочки с творожным дипом",
              "Fresh protein snack with cucumber and tvorog.", "Свежий перекус из огурца с творогом и чесноком.",
              "Mix cottage cheese with yogurt and minced garlic, serve with cucumber sticks.", "Смешайте творог с йогуртом и чесноком, подавайте с палочками огурца.",
              RecipeCategory.Snack, "International", "Интернациональная", 5, 1,
              (cottageCheese, 120), (yogurt, 40), (cucumber, 150), (garlic, 3)),

            R("Pear & Cheese Snack Plate", "Груша с сыром Гауда",
              "Classic sweet-and-savory fruit and cheese pairing.", "Классическое сочетание сладкой груши и сыра.",
              "Slice pear and Gouda cheese onto a plate.", "Нарежьте грушу дольками и подавайте с ломтиками сыра Гауда.",
              RecipeCategory.Snack, "French", "Французская", 3, 1,
              (pear, 150), (cheese, 45)),

            R("Banana Yogurt Smoothie", "Банановый смузи на йогурте и молоке",
              "Creamy 3-ingredient smoothie.", "Нежный смузи из трёх ингредиентов.",
              "Blend banana, Greek yogurt, and milk until smooth.", "Взбейте банан, греческий йогурт и молоко в блендере.",
              RecipeCategory.Dessert, "International", "Интернациональная", 3, 1,
              (banana, 120), (yogurt, 100), (milk, 150)),

            R("Warm Baked Apple with Oats", "Запечённое яблоко с овсянкой и йогуртом",
              "Cozy warm apple dessert.", "Тёплое запечённое яблоко с овсяной крошкой и йогуртом.",
              "Core apple, fill with oats and peanut butter, bake 20 min and top with yogurt.", "Удалите сердцевину яблока, начините хлопьями с пастой, запекайте 20 мин и подавайте с йогуртом.",
              RecipeCategory.Dessert, "European", "Европейская", 25, 1,
              (apple, 180), (oats, 25), (peanutButter, 10), (yogurt, 50))
        };

        dbContext.Recipes.AddRange(recipes);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
