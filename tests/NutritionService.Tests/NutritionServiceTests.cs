using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using NutritionService.Application.Abstractions.Services;
using NutritionService.Application.Features.Nutrition.Dtos;
using NutritionService.Domain.Entities;
using NutritionService.Infrastructure.Persistence.Context;
using Shared.Results;
using Xunit;

namespace NutritionService.Tests;

public class NutritionServiceTests
{
    private static NutritionDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<NutritionDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new NutritionDbContext(options);
    }

    [Fact]
    public async Task GetRecommendations_ShouldFilterMealsByFceCalorieTargetAndMinProtein()
    {
        await using var db = CreateDbContext();
        db.Meals.AddRange(
            new Meal { Id = 1, Name = "Grilled Chicken Bowl", MealType = "Lunch", PrepTimeInMinutes = 20, Difficulty = "Easy" },
            new Meal { Id = 2, Name = "Heavy Pasta", MealType = "Lunch", PrepTimeInMinutes = 30, Difficulty = "Medium" },
            new Meal { Id = 3, Name = "Fruit Salad", MealType = "Lunch", PrepTimeInMinutes = 5, Difficulty = "Easy" });
        db.NutritionFacts.AddRange(
            new NutritionFact { Id = 1, Calories = 550, Protein = 45, Carbs = 40, Fats = 15, Fiber = 6 },
            new NutritionFact { Id = 2, Calories = 2400, Protein = 35, Carbs = 280, Fats = 80, Fiber = 5 },
            new NutritionFact { Id = 3, Calories = 250, Protein = 4, Carbs = 60, Fats = 1, Fiber = 5 });
        await db.SaveChangesAsync();

        var fceClient = new Mock<IFceServiceClient>();
        fceClient.Setup(c => c.GetCalorieTargetAsync(10))
            .ReturnsAsync(Result<CalorieTargetDto>.Success(new CalorieTargetDto { TargetCalories = 2000 }));

        var service = new NutritionService.Infrastructure.Services.NutritionService(db, fceClient.Object);
        var result = await service.GetRecommendationsAsync(10, mealType: "Lunch", maxCalories: null, minProtein: 30);

        result.IsSuccess.Should().BeTrue();
        result.Value!.UserDailyGoalCalories.Should().Be(2000);
        result.Value.RecommendedMeals.Should().ContainSingle(m => m.Name == "Grilled Chicken Bowl");
    }

    [Fact]
    public async Task GetMealPlansByCalories_ShouldMatchWithinPlusMinus200Tolerance()
    {
        await using var db = CreateDbContext();
        db.MealPlans.AddRange(
            new MealPlan { Id = 1, Name = "Cut 1900", Description = "Cut", CalorieTarget = 1900 },
            new MealPlan { Id = 2, Name = "Maintain 2100", Description = "Maintain", CalorieTarget = 2100 },
            new MealPlan { Id = 3, Name = "Bulk 3000", Description = "Bulk", CalorieTarget = 3000 });
        await db.SaveChangesAsync();

        var service = new NutritionService.Infrastructure.Services.NutritionService(db, Mock.Of<IFceServiceClient>());
        var result = await service.GetMealPlansByCaloriesAsync(2000);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Select(p => p.Name).Should().BeEquivalentTo(["Cut 1900", "Maintain 2100"]);
    }
}
