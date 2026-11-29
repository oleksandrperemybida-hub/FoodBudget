using FoodBudget.Core.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace FoodBudget.Infrastructure.Data;

internal static class UserValidationExtensions
{
    public static async Task EnsureUserExistsAsync(
        this ApplicationDbContext dbContext,
        string userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var exists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId, cancellationToken);

        if (!exists)
        {
            throw new UserNotFoundException(userId);
        }
    }
}
