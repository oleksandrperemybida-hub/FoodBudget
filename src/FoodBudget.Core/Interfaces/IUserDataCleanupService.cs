namespace FoodBudget.Core.Interfaces;

/// <summary>
/// Removes all domain data owned by a user upon account deletion.
/// </summary>
public interface IUserDataCleanupService
{
    Task DeleteAllUserDataAsync(string userId, CancellationToken cancellationToken = default);
}
