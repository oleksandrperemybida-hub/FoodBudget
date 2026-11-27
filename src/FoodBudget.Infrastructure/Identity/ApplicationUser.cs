using Microsoft.AspNetCore.Identity;

namespace FoodBudget.Infrastructure.Identity;

/// <summary>
/// Represents an authenticated FoodBudget user stored via ASP.NET Core Identity.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }
    public string PreferredCulture { get; set; } = "en";
    public string PreferredTheme { get; set; } = "light";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
