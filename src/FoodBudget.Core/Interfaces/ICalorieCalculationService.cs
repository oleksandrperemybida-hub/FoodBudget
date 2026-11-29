using FoodBudget.Core.Entities;
using FoodBudget.Core.Models;

namespace FoodBudget.Core.Interfaces;

/// <summary>
/// Calculates approximate daily calorie targets using Mifflin-St Jeor and safety rules.
/// </summary>
public interface ICalorieCalculationService
{
    CalorieTargetResult CalculateDailyTarget(UserProfile profile);
}
