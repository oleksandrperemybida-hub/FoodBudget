using FoodBudget.Core.Entities;
using FoodBudget.Core.Exceptions;
using FoodBudget.Core.Interfaces;
using FoodBudget.Core.Models;
using FoodBudget.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FoodBudget.Infrastructure.Services;

/// <summary>
/// Persists and retrieves user profiles strictly scoped by authenticated UserId.
/// </summary>
public class UserProfileService(ApplicationDbContext dbContext) : IUserProfileService
{
    public async Task<UserProfile?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return await dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
    }

    public async Task<UserProfile> GetOrCreateAsync(
        string userId,
        string? defaultDisplayName = null,
        string? defaultCulture = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var existing = await dbContext.UserProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new UserNotFoundException(userId);

        var resolvedDisplayName = string.IsNullOrWhiteSpace(defaultDisplayName)
            ? user.DisplayName
            : defaultDisplayName.Trim();

        var profile = new UserProfile
        {
            UserId = userId,
            DisplayName = string.IsNullOrWhiteSpace(resolvedDisplayName) ? null : resolvedDisplayName.Trim(),
            PreferredCulture = NormalizeCulture(defaultCulture),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        dbContext.UserProfiles.Add(profile);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return profile;
        }
        catch (DbUpdateException)
        {
            // Concurrent request may have created the unique UserProfile row first
            dbContext.Entry(profile).State = EntityState.Detached;
            var concurrent = await dbContext.UserProfiles
                .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
            if (concurrent is not null)
            {
                return concurrent;
            }
            throw;
        }
    }

    public async Task<UserProfile> SaveProfileAsync(
        string userId,
        UserProfileUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        return await UpsertAsync(userId, request, markOnboardingCompleted: false, cancellationToken);
    }

    public async Task<UserProfile> CompleteOnboardingAsync(
        string userId,
        UserProfileUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        return await UpsertAsync(userId, request, markOnboardingCompleted: true, cancellationToken);
    }

    private async Task<UserProfile> UpsertAsync(
        string userId,
        UserProfileUpdateRequest request,
        bool markOnboardingCompleted,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentNullException.ThrowIfNull(request);

        await dbContext.EnsureUserExistsAsync(userId, cancellationToken);

        var profile = await dbContext.UserProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (profile is null)
        {
            profile = new UserProfile
            {
                UserId = userId,
                CreatedAtUtc = DateTime.UtcNow
            };
            dbContext.UserProfiles.Add(profile);
        }

        profile.DisplayName = TrimOrNull(request.DisplayName, 100);
        profile.PreferredCulture = NormalizeCulture(request.PreferredCulture);
        profile.Country = string.IsNullOrWhiteSpace(request.Country) ? "PL" : request.Country.Trim().ToUpperInvariant();
        profile.Currency = NormalizeCurrency(request.Currency);
        profile.TimeZoneId = string.IsNullOrWhiteSpace(request.TimeZoneId) ? "Europe/Warsaw" : request.TimeZoneId.Trim();
        profile.MeasurementSystem = request.MeasurementSystem;
        profile.HouseholdSize = Math.Clamp(request.HouseholdSize, 1, 20);
        profile.BudgetAmount = request.BudgetAmount < 0 ? 0 : decimal.Round(request.BudgetAmount, 2);
        profile.BudgetPeriod = request.BudgetPeriod;
        profile.WeeklyFoodSpendEstimate = request.WeeklyFoodSpendEstimate is > 0m
            ? decimal.Round(request.WeeklyFoodSpendEstimate.Value, 2)
            : null;

        if (request.PriceCalibrationFactor is > 0m)
        {
            profile.PriceCalibrationFactor = Math.Clamp(decimal.Round(request.PriceCalibrationFactor.Value, 2), 0.25m, 5.00m);
        }
        else if (profile.WeeklyFoodSpendEstimate is > 0m)
        {
            // Baseline reference: ~150 PLN/person/week; calibrated within [0.50, 2.50]
            var baseline = 150m * profile.HouseholdSize;
            profile.PriceCalibrationFactor = Math.Clamp(decimal.Round(profile.WeeklyFoodSpendEstimate.Value / baseline, 2), 0.50m, 2.50m);
        }

        profile.NutritionMode = request.NutritionMode;
        profile.Age = request.Age is >= 1 and <= 120 ? request.Age : null;
        profile.HeightCm = request.HeightCm is >= 50m and <= 260m ? decimal.Round(request.HeightCm.Value, 1) : null;
        profile.WeightKg = request.WeightKg is >= 20m and <= 400m ? decimal.Round(request.WeightKg.Value, 1) : null;
        profile.ActivityLevel = request.ActivityLevel;
        profile.BiologicalSex = request.BiologicalSex;
        profile.ManualCalorieTarget = ClampPositive(request.ManualCalorieTarget, 10000m);
        profile.ManualProteinG = ClampPositive(request.ManualProteinG, 1000m);
        profile.ManualFatG = ClampPositive(request.ManualFatG, 1000m);
        profile.ManualCarbsG = ClampPositive(request.ManualCarbsG, 2000m);
        profile.ManualFiberG = ClampPositive(request.ManualFiberG, 300m);
        profile.ExcludedProducts = NormalizeTerms(request.ExcludedProducts);
        profile.FavoriteProducts = NormalizeTerms(request.FavoriteProducts);

        if (markOnboardingCompleted)
        {
            profile.OnboardingCompleted = true;
        }

        profile.UpdatedAtUtc = DateTime.UtcNow;

        // Keep ApplicationUser.PreferredCulture and DisplayName in sync
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is not null)
        {
            user.PreferredCulture = profile.PreferredCulture;
            user.DisplayName = profile.DisplayName;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return profile;
    }

    private static List<string> NormalizeTerms(IEnumerable<string>? terms)
        => terms is null
            ? []
            : terms.Where(t => !string.IsNullOrWhiteSpace(t))
                   .Select(t => t.Trim())
                   .Distinct(StringComparer.OrdinalIgnoreCase)
                   .Take(100)
                   .ToList();

    private static decimal? ClampPositive(decimal? value, decimal max)
        => value is > 0m ? decimal.Round(Math.Min(value.Value, max), 1) : null;

    private static string NormalizeCulture(string? culture)
        => string.Equals(culture, "ru", StringComparison.OrdinalIgnoreCase) ? "ru" : "en";

    private static string NormalizeCurrency(string? currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            return "PLN";
        }

        var trimmed = currency.Trim().ToUpperInvariant();
        return trimmed.Length > 10 ? trimmed[..10] : trimmed;
    }

    private static string? TrimOrNull(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? trimmed[..maxLength] : trimmed;
    }
}
