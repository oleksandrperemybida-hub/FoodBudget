using FoodBudget.Core.Entities;
using FoodBudget.Core.Models;

namespace FoodBudget.Core.Interfaces;

/// <summary>
/// Manages user profile and onboarding state with strict per-user isolation.
/// </summary>
public interface IUserProfileService
{
    Task<UserProfile?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<UserProfile> GetOrCreateAsync(string userId, string? defaultDisplayName = null, string? defaultCulture = null, CancellationToken cancellationToken = default);
    Task<UserProfile> SaveProfileAsync(string userId, UserProfileUpdateRequest request, CancellationToken cancellationToken = default);
    Task<UserProfile> CompleteOnboardingAsync(string userId, UserProfileUpdateRequest request, CancellationToken cancellationToken = default);
}
