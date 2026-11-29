using System.Text.Json;
using FoodBudget.Core.Entities;
using FoodBudget.Core.Enums;
using FoodBudget.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FoodBudget.Infrastructure.Data;

/// <summary>
/// Entity Framework Core database context for FoodBudget Identity and domain data.
/// </summary>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    public DbSet<ReferencePrice> ReferencePrices => Set<ReferencePrice>();
    public DbSet<PantryItem> PantryItems => Set<PantryItem>();
    public DbSet<PantryTransaction> PantryTransactions => Set<PantryTransaction>();
    public DbSet<MealPlan> MealPlans => Set<MealPlan>();
    public DbSet<MealPlanEntry> MealPlanEntries => Set<MealPlanEntry>();
    public DbSet<ShoppingListItem> ShoppingListItems => Set<ShoppingListItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.DisplayName).HasMaxLength(100);
            entity.Property(u => u.PreferredCulture).HasMaxLength(10).HasDefaultValue("en");
            entity.Property(u => u.PreferredTheme).HasMaxLength(20).HasDefaultValue("light");
        });

        var allergenConverter = new ValueConverter<List<Allergen>, string>(
            v => SerializeAllergens(v),
            v => ParseAllergens(v));

        var allergenComparer = new ValueComparer<List<Allergen>>(
            (c1, c2) => (c1 ?? new List<Allergen>()).SequenceEqual(c2 ?? new List<Allergen>()),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToList());

        var stringListConverter = new ValueConverter<List<string>, string>(
            v => JsonSerializer.Serialize(v ?? new List<string>(), (JsonSerializerOptions?)null),
            v => string.IsNullOrWhiteSpace(v)
                ? new List<string>()
                : JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>());

        var stringListComparer = new ValueComparer<List<string>>(
            (c1, c2) => (c1 ?? new List<string>()).SequenceEqual(c2 ?? new List<string>()),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToList());

        builder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.UserId).IsUnique();
            entity.Property(p => p.UserId).IsRequired().HasMaxLength(450);
            entity.Property(p => p.DisplayName).HasMaxLength(100);
            entity.Property(p => p.PreferredCulture).IsRequired().HasMaxLength(10).HasDefaultValue("en");
            entity.Property(p => p.Country).IsRequired().HasMaxLength(10).HasDefaultValue("PL");
            entity.Property(p => p.Currency).IsRequired().HasMaxLength(10).HasDefaultValue("PLN");
            entity.Property(p => p.TimeZoneId).IsRequired().HasMaxLength(64).HasDefaultValue("Europe/Warsaw");
            entity.Property(p => p.BudgetAmount).HasPrecision(18, 2);
            entity.Property(p => p.WeeklyFoodSpendEstimate).HasPrecision(18, 2);
            entity.Property(p => p.PriceCalibrationFactor).HasPrecision(5, 2).HasDefaultValue(1.00m);
            entity.Property(p => p.HeightCm).HasPrecision(5, 1);
            entity.Property(p => p.WeightKg).HasPrecision(5, 1);
            entity.Property(p => p.ManualCalorieTarget).HasPrecision(7, 1);
            entity.Property(p => p.ManualProteinG).HasPrecision(6, 1);
            entity.Property(p => p.ManualFatG).HasPrecision(6, 1);
            entity.Property(p => p.ManualCarbsG).HasPrecision(6, 1);
            entity.Property(p => p.ManualFiberG).HasPrecision(6, 1);
            entity.Property(p => p.ExcludedProducts)
                .HasConversion(stringListConverter)
                .Metadata.SetValueComparer(stringListComparer);
            entity.Property(p => p.FavoriteProducts)
                .HasConversion(stringListConverter)
                .Metadata.SetValueComparer(stringListComparer);

            entity.HasOne<ApplicationUser>()
                .WithOne()
                .HasForeignKey<UserProfile>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.UserId);
            entity.Property(p => p.UserId).HasMaxLength(450);
            entity.Property(p => p.NameEn).IsRequired().HasMaxLength(160);
            entity.Property(p => p.NameRu).IsRequired().HasMaxLength(160);
            entity.Property(p => p.Brand).HasMaxLength(100);
            entity.Property(p => p.Unit).IsRequired().HasMaxLength(20).HasDefaultValue("g");
            entity.Property(p => p.PackageSize).HasPrecision(10, 2);
            entity.Property(p => p.CaloriesPer100g).HasPrecision(7, 1);
            entity.Property(p => p.ProteinPer100g).HasPrecision(6, 1);
            entity.Property(p => p.FatPer100g).HasPrecision(6, 1);
            entity.Property(p => p.CarbsPer100g).HasPrecision(6, 1);
            entity.Property(p => p.FiberPer100g).HasPrecision(6, 1);
            entity.Property(p => p.NutritionSource).HasMaxLength(160);
            entity.Property(p => p.PackagePrice).HasPrecision(18, 2);
            entity.Property(p => p.Currency).HasMaxLength(10);
            entity.Property(p => p.PriceSource).HasMaxLength(160);
            entity.Property(p => p.Barcode).HasMaxLength(64);
            entity.Property(p => p.Allergens)
                .HasConversion(allergenConverter)
                .Metadata.SetValueComparer(allergenComparer);
        });

        builder.Entity<Recipe>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.HasIndex(r => r.UserId);
            entity.Property(r => r.UserId).HasMaxLength(450);
            entity.Property(r => r.NameEn).IsRequired().HasMaxLength(180);
            entity.Property(r => r.NameRu).IsRequired().HasMaxLength(180);
            entity.Property(r => r.DescriptionEn).HasMaxLength(600);
            entity.Property(r => r.DescriptionRu).HasMaxLength(600);
            entity.Property(r => r.InstructionsEn).HasMaxLength(4000);
            entity.Property(r => r.InstructionsRu).HasMaxLength(4000);
            entity.Property(r => r.ImageKey).HasMaxLength(40).HasDefaultValue("recipes");
            entity.Property(r => r.CuisineEn).HasMaxLength(80);
            entity.Property(r => r.CuisineRu).HasMaxLength(80);
            entity.Property(r => r.Allergens)
                .HasConversion(allergenConverter)
                .Metadata.SetValueComparer(allergenComparer);
        });

        builder.Entity<RecipeIngredient>(entity =>
        {
            entity.HasKey(ri => ri.Id);
            entity.Property(ri => ri.Grams).HasPrecision(10, 2);
            entity.Property(ri => ri.DisplayQuantity).HasPrecision(10, 2);
            entity.Property(ri => ri.DisplayUnit).IsRequired().HasMaxLength(20);
            entity.HasOne(ri => ri.Recipe)
                .WithMany(r => r.Ingredients)
                .HasForeignKey(ri => ri.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(ri => ri.Product)
                .WithMany()
                .HasForeignKey(ri => ri.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ReferencePrice>(entity =>
        {
            entity.HasKey(rp => rp.Id);
            entity.HasIndex(rp => new { rp.Country, rp.Currency });
            entity.Property(rp => rp.ItemName).IsRequired().HasMaxLength(180);
            entity.Property(rp => rp.Country).IsRequired().HasMaxLength(10);
            entity.Property(rp => rp.Currency).IsRequired().HasMaxLength(10);
            entity.Property(rp => rp.PricePerUnit).HasPrecision(18, 2);
            entity.Property(rp => rp.Unit).IsRequired().HasMaxLength(20);
            entity.Property(rp => rp.UnitGrams).HasPrecision(10, 2);
            entity.Property(rp => rp.SourceName).IsRequired().HasMaxLength(180);
            entity.Property(rp => rp.SourceUrl).HasMaxLength(400);
            entity.HasOne(rp => rp.Product)
                .WithMany()
                .HasForeignKey(rp => rp.ProductId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<PantryItem>(entity =>
        {
            entity.HasKey(i => i.Id);
            entity.HasIndex(i => i.UserId);
            entity.Property(i => i.UserId).IsRequired().HasMaxLength(450);
            entity.Property(i => i.Name).IsRequired().HasMaxLength(160);
            entity.Property(i => i.Quantity).HasPrecision(10, 2);
            entity.Property(i => i.Unit).IsRequired().HasMaxLength(20);
            entity.Property(i => i.Price).HasPrecision(18, 2);
            entity.Property(i => i.Currency).HasMaxLength(10);
            entity.Property(i => i.Notes).HasMaxLength(300);
            entity.HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<PantryTransaction>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.HasIndex(t => new { t.UserId, t.CreatedAtUtc });
            entity.Property(t => t.UserId).IsRequired().HasMaxLength(450);
            entity.Property(t => t.ItemName).IsRequired().HasMaxLength(160);
            entity.Property(t => t.QuantityDelta).HasPrecision(10, 2);
            entity.Property(t => t.Notes).HasMaxLength(300);
        });

        builder.Entity<MealPlan>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).ValueGeneratedNever();
            entity.HasIndex(p => new { p.UserId, p.CreatedAtUtc });
            entity.Property(p => p.UserId).IsRequired().HasMaxLength(450);
            entity.Property(p => p.BudgetLimit).HasPrecision(18, 2);
            entity.Property(p => p.Currency).IsRequired().HasMaxLength(10);
        });

        builder.Entity<MealPlanEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.TitleEn).IsRequired().HasMaxLength(180);
            entity.Property(e => e.TitleRu).IsRequired().HasMaxLength(180);
            entity.Property(e => e.CaloriesPerServing).HasPrecision(7, 1);
            entity.Property(e => e.ProteinPerServing).HasPrecision(6, 1);
            entity.Property(e => e.FatPerServing).HasPrecision(6, 1);
            entity.Property(e => e.CarbsPerServing).HasPrecision(6, 1);
            entity.Property(e => e.EstimatedCost).HasPrecision(18, 2);
            entity.Property(e => e.Currency).HasMaxLength(10);
            entity.HasOne(e => e.MealPlan)
                .WithMany(p => p.Entries)
                .HasForeignKey(e => e.MealPlanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ShoppingListItem>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Id).ValueGeneratedNever();
            entity.HasIndex(s => s.UserId);
            entity.Property(s => s.UserId).IsRequired().HasMaxLength(450);
            entity.Property(s => s.NameEn).IsRequired().HasMaxLength(160);
            entity.Property(s => s.NameRu).IsRequired().HasMaxLength(160);
            entity.Property(s => s.RequiredGrams).HasPrecision(10, 2);
            entity.Property(s => s.InPantryGrams).HasPrecision(10, 2);
            entity.Property(s => s.ToBuyGrams).HasPrecision(10, 2);
            entity.Property(s => s.Unit).IsRequired().HasMaxLength(20);
            entity.Property(s => s.EstimatedCost).HasPrecision(18, 2);
            entity.Property(s => s.PaidAmount).HasPrecision(18, 2);
            entity.Property(s => s.Currency).HasMaxLength(10);
        });
    }

    private static string SerializeAllergens(List<Allergen>? allergens)
        => allergens is null or { Count: 0 } ? string.Empty : string.Join(',', allergens.Distinct());

    private static List<Allergen> ParseAllergens(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var result = new List<Allergen>();
        foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Enum.TryParse<Allergen>(part, out var parsed) && !result.Contains(parsed))
            {
                result.Add(parsed);
            }
        }
        return result;
    }
}
