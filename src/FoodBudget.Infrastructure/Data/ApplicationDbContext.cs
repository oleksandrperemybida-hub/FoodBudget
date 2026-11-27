using FoodBudget.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FoodBudget.Infrastructure.Data;

/// <summary>
/// Entity Framework Core database context for FoodBudget Identity and domain data.
/// </summary>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.DisplayName).HasMaxLength(100);
            entity.Property(u => u.PreferredCulture).HasMaxLength(10).HasDefaultValue("en");
            entity.Property(u => u.PreferredTheme).HasMaxLength(20).HasDefaultValue("light");
        });
    }
}
