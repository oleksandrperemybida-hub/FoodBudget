using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoodBudget.Infrastructure.Data;

/// <summary>
/// Idempotent seed catalog containing bilingual products and 32 original RU/EN recipes.
/// Nutrition values are approximate reference data (USDA FoodData Central / standard food tables).
/// </summary>
public static class SeedData
{
    public static async Task EnsureSeededAsync(ApplicationDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Recipes.AnyAsync(r => r.UserId == null, cancellationToken))
        {
            return;
        }

        var today = new DateOnly(2026, 11, 29);
        const string usdaApprox = "USDA FoodData Central (approx.)";
        const string marketApprox = "Market reference (approx.)";

        Product P(
            string en, string ru, ProductType type, ProductCategory cat,
            decimal pkgSize, string unit, decimal kcal, decimal p, decimal f, decimal c, decimal fib,
            decimal? pricePln, bool veg, bool vegan, params Allergen[] allergens) => new()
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
            PackagePrice = pricePln,
            Currency = pricePln.HasValue ? "PLN" : null,
            PriceSource = pricePln.HasValue ? marketApprox : null,
            PriceLastUpdated = pricePln.HasValue ? today : null,
            Allergens = allergens.ToList(),
            IsVegetarian = veg,
            IsVegan = vegan
        };

        // 36 products covering raw ingredients, semi-finished, prepared meals, and packaged foods
        var oats = P("Rolled oats", "Овсяные хлопья", ProductType.RawIngredient, ProductCategory.GrainsPasta, 500m, "g", 379m, 13.2m, 6.5m, 67.7m, 10.1m, 4.50m, true, true, Allergen.Gluten);
        var milk = P("Milk 2%", "Молоко 2%", ProductType.RawIngredient, ProductCategory.Dairy, 1000m, "g", 50m, 3.3m, 2.0m, 4.8m, 0m, 3.99m, true, false, Allergen.Milk);
        var eggs = P("Chicken eggs", "Куриные яйца", ProductType.RawIngredient, ProductCategory.Dairy, 600m, "g", 143m, 12.6m, 9.5m, 0.7m, 0m, 9.50m, true, false, Allergen.Eggs);
        var chicken = P("Chicken breast", "Куриное филе", ProductType.RawIngredient, ProductCategory.MeatPoultry, 500m, "g", 165m, 31.0m, 3.6m, 0m, 0m, 14.99m, false, false);
        var turkey = P("Ground turkey", "Фарш из индейки", ProductType.RawIngredient, ProductCategory.MeatPoultry, 500m, "g", 149m, 20.0m, 7.5m, 0m, 0m, 15.99m, false, false);
        var beef = P("Lean ground beef", "Говяжий фарш", ProductType.RawIngredient, ProductCategory.MeatPoultry, 500m, "g", 215m, 20.0m, 14.5m, 0m, 0m, 18.99m, false, false);
        var salmon = P("Salmon fillet", "Филе лосося", ProductType.RawIngredient, ProductCategory.FishSeafood, 300m, "g", 208m, 20.4m, 13.4m, 0m, 0m, 24.90m, false, false, Allergen.Fish);
        var tuna = P("Canned tuna in water", "Тунец консервированный", ProductType.PackagedFood, ProductCategory.FishSeafood, 170m, "g", 116m, 25.5m, 0.8m, 0m, 0m, 7.99m, false, false, Allergen.Fish);
        var rice = P("White rice", "Рис белый", ProductType.RawIngredient, ProductCategory.GrainsPasta, 1000m, "g", 360m, 7.1m, 0.7m, 79.0m, 1.3m, 6.49m, true, true);
        var buckwheat = P("Buckwheat groats", "Гречневая крупа", ProductType.RawIngredient, ProductCategory.GrainsPasta, 400m, "g", 343m, 13.3m, 3.4m, 71.5m, 10.0m, 5.29m, true, true);
        var pasta = P("Durum wheat pasta", "Макароны из твёрдых сортов", ProductType.RawIngredient, ProductCategory.GrainsPasta, 500m, "g", 359m, 12.5m, 1.5m, 72.0m, 3.2m, 4.99m, true, true, Allergen.Gluten);
        var bread = P("Whole grain bread", "Цельнозерновой хлеб", ProductType.PackagedFood, ProductCategory.Bakery, 500m, "g", 247m, 9.0m, 3.4m, 43.0m, 6.8m, 5.99m, true, true, Allergen.Gluten);
        var tortilla = P("Wheat tortillas", "Пшеничные тортильи", ProductType.PackagedFood, ProductCategory.Bakery, 360m, "g", 312m, 8.2m, 7.5m, 51.0m, 3.0m, 6.99m, true, true, Allergen.Gluten);
        var potato = P("Potatoes", "Картофель", ProductType.RawIngredient, ProductCategory.Vegetables, 1000m, "g", 77m, 2.0m, 0.1m, 17.5m, 2.2m, 3.49m, true, true);
        var tomato = P("Tomatoes", "Помидоры", ProductType.RawIngredient, ProductCategory.Vegetables, 500m, "g", 18m, 0.9m, 0.2m, 3.9m, 1.2m, 6.50m, true, true);
        var cucumber = P("Cucumbers", "Огурцы", ProductType.RawIngredient, ProductCategory.Vegetables, 500m, "g", 15m, 0.7m, 0.1m, 3.6m, 0.5m, 5.50m, true, true);
        var onion = P("Yellow onions", "Репчатый лук", ProductType.RawIngredient, ProductCategory.Vegetables, 1000m, "g", 40m, 1.1m, 0.1m, 9.3m, 1.7m, 3.29m, true, true);
        var carrot = P("Carrots", "Морковь", ProductType.RawIngredient, ProductCategory.Vegetables, 1000m, "g", 41m, 0.9m, 0.2m, 9.6m, 2.8m, 3.49m, true, true);
        var broccoli = P("Broccoli", "Брокколи", ProductType.RawIngredient, ProductCategory.Vegetables, 500m, "g", 34m, 2.8m, 0.4m, 6.6m, 2.6m, 6.99m, true, true);
        var bellPepper = P("Bell pepper", "Болгарский перец", ProductType.RawIngredient, ProductCategory.Vegetables, 500m, "g", 31m, 1.0m, 0.3m, 6.0m, 2.1m, 7.99m, true, true);
        var banana = P("Bananas", "Бананы", ProductType.RawIngredient, ProductCategory.Fruits, 1000m, "g", 89m, 1.1m, 0.3m, 22.8m, 2.6m, 6.99m, true, true);
        var apple = P("Apples", "Яблоки", ProductType.RawIngredient, ProductCategory.Fruits, 1000m, "g", 52m, 0.3m, 0.2m, 13.8m, 2.4m, 4.49m, true, true);
        var yogurt = P("Greek yogurt", "Греческий йогурт", ProductType.PackagedFood, ProductCategory.Dairy, 400m, "g", 97m, 9.0m, 5.0m, 3.9m, 0m, 4.99m, true, false, Allergen.Milk);
        var cottageCheese = P("Cottage cheese (Tvorog)", "Творог 5%", ProductType.PackagedFood, ProductCategory.Dairy, 250m, "g", 121m, 17.0m, 5.0m, 2.0m, 0m, 4.79m, true, false, Allergen.Milk);
        var cheese = P("Gouda cheese", "Сыр Гауда", ProductType.PackagedFood, ProductCategory.Dairy, 250m, "g", 356m, 24.9m, 27.4m, 2.2m, 0m, 9.99m, true, false, Allergen.Milk);
        var lentils = P("Red lentils", "Красная чечевица", ProductType.RawIngredient, ProductCategory.LegumesNuts, 500m, "g", 352m, 24.6m, 1.1m, 60.1m, 10.8m, 6.99m, true, true);
        var chickpeas = P("Canned chickpeas", "Нут консервированный", ProductType.PackagedFood, ProductCategory.LegumesNuts, 400m, "g", 119m, 6.3m, 2.1m, 18.3m, 5.4m, 4.99m, true, true);
        var peanutButter = P("Peanut butter", "Арахисовая паста", ProductType.PackagedFood, ProductCategory.LegumesNuts, 500m, "g", 588m, 25.0m, 50.0m, 20.0m, 6.0m, 13.99m, true, true, Allergen.Peanuts);
        var oliveOil = P("Olive oil", "Оливковое масло", ProductType.RawIngredient, ProductCategory.OilsCondiments, 500m, "g", 884m, 0m, 100m, 0m, 0m, 22.99m, true, true);
        var tomatoSauce = P("Tomato passata", "Томатный соус", ProductType.PackagedFood, ProductCategory.OilsCondiments, 500m, "g", 35m, 1.5m, 0.2m, 6.5m, 1.5m, 4.99m, true, true);
        var soySauce = P("Soy sauce", "Соевый соус", ProductType.PackagedFood, ProductCategory.OilsCondiments, 250m, "g", 53m, 8.1m, 0.6m, 4.9m, 0.8m, 7.99m, true, true, Allergen.Soy, Allergen.Gluten);
        var frozenPizza = P("Frozen Margherita pizza", "Замороженная пицца Маргарита", ProductType.SemiFinished, ProductCategory.Frozen, 350m, "g", 248m, 9.5m, 8.2m, 33.5m, 2.1m, 11.99m, true, false, Allergen.Gluten, Allergen.Milk);
        var pelmeni = P("Frozen meat dumplings (Pelmeni)", "Пельмени замороженные", ProductType.SemiFinished, ProductCategory.Frozen, 450m, "g", 235m, 10.5m, 9.0m, 28.0m, 1.2m, 12.49m, false, false, Allergen.Gluten);
        var frozenVegMix = P("Frozen vegetable mix", "Замороженная овощная смесь", ProductType.SemiFinished, ProductCategory.Frozen, 450m, "g", 42m, 2.1m, 0.3m, 7.5m, 3.0m, 5.99m, true, true);
        var readyChickenBowl = P("Ready-to-eat chicken rice bowl", "Готовый боул с курицей и рисом", ProductType.PreparedMeal, ProductCategory.ReadyMeals, 400m, "g", 155m, 11.5m, 4.2m, 17.5m, 1.8m, 15.99m, false, false);
        var burgerPatty = P("Ready beef burger", "Готовый говяжий бургер", ProductType.PreparedMeal, ProductCategory.ReadyMeals, 220m, "g", 265m, 14.0m, 13.5m, 22.0m, 1.5m, null, false, false, Allergen.Gluten, Allergen.Sesame);

        var products = new[]
        {
            oats, milk, eggs, chicken, turkey, beef, salmon, tuna, rice, buckwheat,
            pasta, bread, tortilla, potato, tomato, cucumber, onion, carrot, broccoli, bellPepper,
            banana, apple, yogurt, cottageCheese, cheese, lentils, chickpeas, peanutButter,
            oliveOil, tomatoSauce, soySauce, frozenPizza, pelmeni, frozenVegMix, readyChickenBowl, burgerPatty
        };

        dbContext.Products.AddRange(products);

        Recipe R(
            string nameEn, string nameRu,
            string descEn, string descRu,
            string instrEn, string instrRu,
            RecipeCategory cat, RecipeType type,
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
                RecipeType = type,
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

        // 32 original RU/EN recipes
        var recipes = new[]
        {
            R("Banana Milk Oatmeal", "Овсянка с бананом и молоком",
              "Warm comforting oats topped with sliced banana.", "Тёплая сытная овсянка с нарезанным бананом.",
              "Simmer oats in milk for 5 minutes, top with sliced banana.", "Варите хлопья в молоке 5 минут, добавьте нарезанный банан.",
              RecipeCategory.Breakfast, RecipeType.FullCooking, "International", "Интернациональная", 8, 1,
              (oats, 60), (milk, 200), (banana, 100)),

            R("Peanut Butter Oat Bowl", "Овсянка с арахисовой пастой и яблоком",
              "High-energy vegan breakfast bowl.", "Сытный веганский завтрак с арахисовой пастой.",
              "Cook oats in water, stir in peanut butter and diced apple.", "Сварите овсянку на воде, вмешайте пасту и кусочки яблока.",
              RecipeCategory.Breakfast, RecipeType.FullCooking, "American", "Американская", 8, 1,
              (oats, 60), (peanutButter, 20), (apple, 120)),

            R("Tomato & Cheese Omelette", "Омлет с помидорами и сыром",
              "Quick protein-rich breakfast omelette.", "Быстрый белковый омлет на сковороде.",
              "Whisk eggs with milk, pour into oiled pan, add tomato and cheese.", "Взбейте яйца с молоком, вылейте на сковороду, добавьте томаты и сыр.",
              RecipeCategory.Breakfast, RecipeType.FullCooking, "French", "Французская", 10, 1,
              (eggs, 150), (milk, 40), (tomato, 80), (cheese, 25), (oliveOil, 5)),

            R("Cottage Cheese with Banana", "Творог с греческим йогуртом и бананом",
              "No-cook high-protein breakfast.", "Белковый завтрак без готовки за 3 минуты.",
              "Mix cottage cheese with yogurt and top with sliced banana.", "Смешайте творог с йогуртом и добавьте ломтики банана.",
              RecipeCategory.Breakfast, RecipeType.ReadyToEat, "Eastern European", "Восточноевропейская", 3, 1,
              (cottageCheese, 150), (yogurt, 60), (banana, 100)),

            R("Crispy Egg & Cheese Toast", "Тосты с яйцом и сыром",
              "Simple toasted bread with fried egg and melted cheese.", "Хрустящие тосты с глазуньей и расплавленным сыром.",
              "Toast bread, fry eggs in oil, assemble with cheese and cucumber.", "Подсушите хлеб, пожарьте яйца, выложите с сыром и огурцом.",
              RecipeCategory.Breakfast, RecipeType.FullCooking, "International", "Интернациональная", 10, 1,
              (bread, 80), (eggs, 110), (cheese, 30), (cucumber, 60), (oliveOil, 5)),

            R("Greek Yogurt Apple Bowl", "Греческий йогурт с яблоком и хлопьями",
              "Fresh creamy bowl ready in minutes.", "Лёгкий и быстрый завтрак с яблоком.",
              "Combine yogurt, diced apple, and dry rolled oats.", "Смешайте йогурт, нарезанное яблоко и овсяные хлопья.",
              RecipeCategory.Breakfast, RecipeType.ReadyToEat, "Mediterranean", "Средиземноморская", 4, 1,
              (yogurt, 180), (apple, 120), (oats, 30)),

            R("Chicken & Rice Skillet", "Курица с рисом и овощами",
              "Balanced everyday lunch with tender chicken breast.", "Сбалансированный обед с куриным филе и рисом.",
              "Boil rice. Sauté diced chicken, onion, and carrot, then combine.", "Отварите рис. Обжарьте курицу с луком и морковью, соедините.",
              RecipeCategory.Lunch, RecipeType.FullCooking, "International", "Интернациональная", 25, 2,
              (chicken, 300), (rice, 150), (onion, 80), (carrot, 80), (oliveOil, 10)),

            R("Buckwheat with Turkey", "Гречка с индейкой и луком",
              "Hearty comfort bowl rich in protein and iron.", "Сытная гречка с фаршем из индейки.",
              "Cook buckwheat. Brown turkey with onion and carrot, mix together.", "Сварите гречку. Обжарьте индейку с луком и морковью и смешайте.",
              RecipeCategory.Lunch, RecipeType.FullCooking, "Eastern European", "Восточноевропейская", 25, 2,
              (buckwheat, 160), (turkey, 300), (onion, 80), (carrot, 80), (oliveOil, 10)),

            R("Classic Tomato Pasta", "Паста в томатном соусе с сыром",
              "Affordable pasta dinner with rich tomato passata.", "Быстрая и недорогая паста с томатным соусом.",
              "Boil pasta. Simmer onion in olive oil, add passata, toss with pasta and cheese.", "Отварите пасту. Обжарьте лук, добавьте томатный соус, смешайте с сыром.",
              RecipeCategory.Dinner, RecipeType.FullCooking, "Italian", "Итальянская", 20, 2,
              (pasta, 180), (tomatoSauce, 250), (onion, 70), (cheese, 40), (oliveOil, 10)),

            R("Beef Bolognese Pasta", "Паста Болоньезе с говяжьим фаршем",
              "Rich meat sauce over durum pasta.", "Классическая паста с мясным томатным соусом.",
              "Brown beef with onion and carrot, simmer in tomato sauce, serve over pasta.", "Обжарьте фарш с луком и морковью, тушите в соусе, подавайте с пастой.",
              RecipeCategory.Dinner, RecipeType.FullCooking, "Italian", "Итальянская", 30, 2,
              (pasta, 180), (beef, 280), (tomatoSauce, 250), (onion, 70), (carrot, 60), (oliveOil, 10)),

            R("Baked Salmon & Potatoes", "Запечённый лосось с картофелем и брокколи",
              "Omega-3 rich oven dinner.", "Полезный ужин в духовке с лососем и овощами.",
              "Roast potato wedges 20 min, add salmon and broccoli for 15 min more.", "Запекайте дольки картофеля 20 мин, добавьте лосось и брокколи ещё на 15 мин.",
              RecipeCategory.Dinner, RecipeType.FullCooking, "Nordic", "Скандинавская", 35, 2,
              (salmon, 260), (potato, 400), (broccoli, 200), (oliveOil, 12)),

            R("Red Lentil Vegetable Curry", "Овощное рагу с красной чечевицей",
              "Budget-friendly vegan protein meal.", "Сытное веганское блюдо из красной чечевицы.",
              "Simmer lentils with tomato sauce, onion, carrot, and bell pepper for 20 min.", "Тушите чечевицу с томатным соусом, луком, морковью и перцем 20 мин.",
              RecipeCategory.Dinner, RecipeType.FullCooking, "Indian", "Индийская", 25, 2,
              (lentils, 180), (tomatoSauce, 200), (onion, 80), (carrot, 80), (bellPepper, 100), (oliveOil, 10)),

            R("Chicken Broccoli Stir-Fry", "Курица с брокколи в соевом соусе",
              "Fast pan-seared chicken with crisp vegetables.", "Быстрое блюдо на воке с соевым соусом.",
              "Stir-fry chicken strips with broccoli and pepper, glaze with soy sauce, serve with rice.", "Обжарьте курицу с брокколи и перцем, добавьте соевый соус, подавайте с рисом.",
              RecipeCategory.Dinner, RecipeType.FullCooking, "Asian", "Азиатская", 20, 2,
              (chicken, 280), (broccoli, 200), (bellPepper, 100), (soySauce, 25), (rice, 140), (oliveOil, 10)),

            R("Tuna & Chickpea Salad", "Салат с тунцом и нутом",
              "High-protein no-cook salad ready in 5 minutes.", "Белковый салат без готовки за 5 минут.",
              "Drain tuna and chickpeas, toss with diced tomato, cucumber, and olive oil.", "Слейте жидкость с тунца и нута, смешайте с томатами, огурцом и маслом.",
              RecipeCategory.Salad, RecipeType.ReadyToEat, "Mediterranean", "Средиземноморская", 5, 2,
              (tuna, 170), (chickpeas, 200), (tomato, 150), (cucumber, 150), (oliveOil, 12)),

            R("Fresh Garden Vegetable Salad", "Свежий овощной салат с сыром",
              "Crisp everyday salad with tomatoes, cucumber, and Gouda.", "Лёгкий повседневный салат со свежими овощами.",
              "Chop tomatoes, cucumber, bell pepper, add cubed cheese and olive oil.", "Нарежьте томаты, огурец и перец, добавьте сыр и заправьте маслом.",
              RecipeCategory.Salad, RecipeType.ReadyToEat, "Mediterranean", "Средиземноморская", 7, 2,
              (tomato, 200), (cucumber, 200), (bellPepper, 120), (cheese, 60), (oliveOil, 12)),

            R("Chicken & Potato Soup", "Куриный суп с картофелем и морковью",
              "Light comforting homemade soup.", "Лёгкий домашний куриный суп.",
              "Simmer chicken, diced potatoes, carrot, and onion in water for 25 minutes.", "Варите курицу с картофелем, морковью и луком 25 минут.",
              RecipeCategory.Soup, RecipeType.FullCooking, "Eastern European", "Восточноевропейская", 30, 3,
              (chicken, 300), (potato, 350), (carrot, 100), (onion, 70), (oliveOil, 8)),

            R("Creamy Lentil Tomato Soup", "Томатный суп с красной чечевицей",
              "Velvety vegan soup packed with fiber.", "Густой веганский суп с чечевицей.",
              "Sauté onion and carrot, add lentils, tomato sauce, and water, simmer 20 min.", "Пассеруйте лук и морковь, добавьте чечевицу, томатный соус и воду, варите 20 мин.",
              RecipeCategory.Soup, RecipeType.FullCooking, "Middle Eastern", "Ближневосточная", 25, 3,
              (lentils, 180), (tomatoSauce, 250), (onion, 80), (carrot, 90), (oliveOil, 10)),

            R("Chicken Tortilla Wrap", "Ролл в тортилье с курицей и овощами",
              "Portable lunch wrap with Greek yogurt dressing.", "Удобная тортилья с курицей, овощами и йогуртом.",
              "Pan-sear chicken strips, wrap in tortilla with tomato, cucumber, and yogurt.", "Обжарьте курицу, заверните в тортилью с томатами, огурцом и йогуртом.",
              RecipeCategory.QuickMeal, RecipeType.FullCooking, "Tex-Mex", "Текс-Мекс", 15, 2,
              (tortilla, 120), (chicken, 220), (tomato, 100), (cucumber, 100), (yogurt, 60), (oliveOil, 5)),

            R("Cheesy Bean Quesadilla", "Кесадилья с нутом и сыром",
              "Crispy skillet tortilla melted with cheese and chickpeas.", "Хрустящая кесадилья с сыром и нутом на сковороде.",
              "Mash chickpeas with tomato sauce, spread on tortilla with cheese, toast both sides.", "Разомните нут с томатным соусом, выложите с сыром на тортилью и обжарьте.",
              RecipeCategory.QuickMeal, RecipeType.FullCooking, "Tex-Mex", "Текс-Мекс", 12, 2,
              (tortilla, 120), (chickpeas, 160), (cheese, 70), (tomatoSauce, 50), (oliveOil, 5)),

            R("Tuna Sandwich Melt", "Горячий бутерброд с тунцом и сыром",
              "Quick budget sandwich for busy days.", "Быстрый сытный сэндвич с тунцом.",
              "Mix tuna with yogurt, spread on bread, top with cheese and toast.", "Смешайте тунца с йогуртом, выложите на хлеб с сыром и подрумяньте.",
              RecipeCategory.QuickMeal, RecipeType.FullCooking, "International", "Интернациональная", 8, 1,
              (bread, 80), (tuna, 85), (yogurt, 25), (cheese, 30)),

            R("Margherita Frozen Pizza", "Пицца Маргарита (полуфабрикат)",
              "Convenient oven-baked pizza — zero judgement in Flexible mode.", "Удобная пицца из духовки за 12 минут.",
              "Bake frozen pizza at 220°C for 12 minutes until golden.", "Выпекайте замороженную пиццу при 220°C 12 минут до золотистой корочки.",
              RecipeCategory.Dinner, RecipeType.SemiPrepared, "Italian", "Итальянская", 14, 2,
              (frozenPizza, 350)),

            R("Boiled Pelmeni with Yogurt", "Пельмени с греческим йогуртом",
              "Classic fast semi-prepared meal.", "Быстрый и сытный ужин из пельменей.",
              "Boil pelmeni in salted water for 7 minutes, serve with yogurt.", "Варите пельмени в подсоленной воде 7 минут, подавайте с йогуртом.",
              RecipeCategory.Dinner, RecipeType.SemiPrepared, "Eastern European", "Восточноевропейская", 10, 2,
              (pelmeni, 450), (yogurt, 60)),

            R("Turkey & Veggie Mix Skillet", "Индейка с замороженными овощами",
              "One-pan 15-minute dinner using frozen vegetable mix.", "Быстрая сковорода с индейкой и овощной смесью.",
              "Brown ground turkey, add frozen vegetable mix and soy sauce, cook 10 min.", "Обжарьте фарш из индейки, добавьте овощную смесь и соевый соус, тушите 10 мин.",
              RecipeCategory.Dinner, RecipeType.SemiPrepared, "International", "Интернациональная", 15, 2,
              (turkey, 300), (frozenVegMix, 350), (soySauce, 20), (oliveOil, 8)),

            R("Ready Chicken Rice Bowl", "Готовый боул с курицей и рисом",
              "Zero-effort prepared meal ready in 3 minutes.", "Готовое блюдо — достаточно разогреть 3 минуты.",
              "Heat the prepared chicken rice bowl according to package instructions.", "Разогрейте готовый боул по инструкции на упаковке.",
              RecipeCategory.Lunch, RecipeType.ReadyToEat, "International", "Интернациональная", 4, 1,
              (readyChickenBowl, 400)),

            R("Quick Beef Burger", "Готовый говяжий бургер с салатом",
              "Prepared beef burger paired with fresh tomato and cucumber.", "Готовый бургер с добавлением свежих овощей.",
              "Warm the burger and serve with sliced tomato and cucumber.", "Разогрейте бургер и подавайте со свежими томатами и огурцом.",
              RecipeCategory.QuickMeal, RecipeType.ReadyToEat, "American", "Американская", 5, 1,
              (burgerPatty, 220), (tomato, 70), (cucumber, 70)),

            R("Pan-Fried Potatoes & Eggs", "Жареный картофель с яйцом и луком",
              "Classic budget-friendly comfort dinner.", "Бюджетный домашний ужин из картофеля и яиц.",
              "Fry sliced potatoes and onion until tender, crack eggs on top and cover.", "Обжарьте картофель с луком до готовности, вбейте яйца и накройте крышкой.",
              RecipeCategory.Dinner, RecipeType.FullCooking, "Eastern European", "Восточноевропейская", 25, 2,
              (potato, 450), (onion, 80), (eggs, 150), (oliveOil, 15)),

            R("Chickpea Rice Pilaf", "Плов с нутом и морковью",
              "Fragrant plant-based rice dish.", "Ароматный веганский рис с нутом и овощами.",
              "Sauté onion and carrot, add rice, chickpeas, and water, simmer 18 min.", "Обжарьте лук и морковь, добавьте рис, нут и воду, тушите 18 мин.",
              RecipeCategory.Lunch, RecipeType.FullCooking, "Middle Eastern", "Ближневосточная", 25, 2,
              (rice, 160), (chickpeas, 200), (carrot, 100), (onion, 70), (oliveOil, 12)),

            R("Buckwheat & Mushroom-Free Veggie Bowl", "Гречка с овощами и оливковым маслом",
              "Simple vegan buckwheat with bell pepper and broccoli.", "Постная гречка с брокколи и сладким перцем.",
              "Cook buckwheat, sauté broccoli and bell pepper in olive oil, combine.", "Сварите гречку, обжарьте брокколи и перец на масле, соедините.",
              RecipeCategory.Lunch, RecipeType.FullCooking, "Eastern European", "Восточноевропейская", 20, 2,
              (buckwheat, 160), (broccoli, 200), (bellPepper, 120), (oliveOil, 10)),

            R("Apple Peanut Butter Snack", "Яблочные дольки с арахисовой пастой",
              "Crunchy sweet-and-salty snack in 2 minutes.", "Полезный перекус за 2 минуты.",
              "Slice apple and serve with peanut butter for dipping.", "Нарежьте яблоко дольками и подавайте с арахисовой пастой.",
              RecipeCategory.Snack, RecipeType.ReadyToEat, "American", "Американская", 2, 1,
              (apple, 150), (peanutButter, 25)),

            R("Banana Yogurt Smoothie", "Банановый смузи на йогурте и молоке",
              "Creamy 3-ingredient smoothie.", "Нежный смузи из трёх ингредиентов.",
              "Blend banana, Greek yogurt, and milk until smooth.", "Взбейте банан, греческий йогурт и молоко в блендере.",
              RecipeCategory.Dessert, RecipeType.ReadyToEat, "International", "Интернациональная", 3, 1,
              (banana, 120), (yogurt, 100), (milk, 150)),

            R("Cottage Cheese Pancakes (Syrniki)", "Домашние сырники из творога",
              "Golden pan-fried curd pancakes.", "Нежные домашние сырники с яйцом.",
              "Mix cottage cheese, egg, and oats; form patties and pan-fry in oil.", "Смешайте творог, яйцо и перемолотые хлопья, обжарьте с двух сторон.",
              RecipeCategory.Breakfast, RecipeType.FullCooking, "Eastern European", "Восточноевропейская", 18, 2,
              (cottageCheese, 250), (eggs, 55), (oats, 40), (oliveOil, 10)),

            R("Beef & Potato Skillet", "Говяжий фарш с картофелем и перцем",
              "Hearty one-pan family dinner.", "Сытный ужин на одной сковороде для всей семьи.",
              "Brown beef with onion, add diced potato and bell pepper, cover and cook 20 min.", "Обжарьте фарш с луком, добавьте картофель и перец, тушите 20 мин.",
              RecipeCategory.Dinner, RecipeType.FullCooking, "International", "Интернациональная", 30, 3,
              (beef, 350), (potato, 450), (bellPepper, 120), (onion, 80), (oliveOil, 10))
        };

        dbContext.Recipes.AddRange(recipes);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
