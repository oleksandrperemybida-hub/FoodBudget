namespace FoodBudget.Core.Exceptions;

/// <summary>
/// Raised when an authenticated request references a UserId that does not exist in the identity store.
/// </summary>
public sealed class UserNotFoundException(string userId)
    : InvalidOperationException($"User '{userId}' does not exist in the identity store.")
{
    public string UserId { get; } = userId;
}
