using FCEService.Application.DTOs;
using FCEService.Domain.Entities;
using FCEService.Domain.Enums;
using FCEService.Infrastructure.Persistence.Context;
using FCEService.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FCEService.Tests;

public class FitnessCalculationEngineTests
{
    private static FCEDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<FCEDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new FCEDbContext(options);
    }

    [Fact]
    public async Task CalculateAsync_MaleIntermediateLoseWeight_ShouldMatchMifflinStJeorFormula()
    {
        await using var db = CreateDbContext();
        db.UserFitnessStats.Add(new UserFitnessStats
        {
            Id = 1,
            Weight = 80,
            Height = 180,
            Age = 28,
            Gender = "Male",
            ActivityLevel = ActivityLevel.Intermediate,
            Goal = Goal.LoseWeight
        });
        await db.SaveChangesAsync();

        var service = new FitnessService(db);
        var result = await service.CalculateAsync(new CalculateRequest { UserId = 1 });

        // BMR = 10*80 + 6.25*180 - 5*28 + 5 = 1790
        // TDEE = 1790 * 1.55 = 2774.5
        // Target = 2774.5 - 500 = 2274.5 -> Normal (1801..2500)
        result.IsSuccess.Should().BeTrue();
        result.Value!.Bmr.Should().BeApproximately(1790, 0.01);
        result.Value.Tdee.Should().BeApproximately(2774.5, 0.01);
        result.Value.CalorieTarget.Should().BeApproximately(2274.5, 0.01);
        result.Value.Status.Should().Be("Normal");
    }

    [Fact]
    public async Task CalculateAsync_FemaleRookieGainWeight_ShouldMatchMifflinStJeorFormula()
    {
        await using var db = CreateDbContext();
        db.UserFitnessStats.Add(new UserFitnessStats
        {
            Id = 2,
            Weight = 60,
            Height = 165,
            Age = 25,
            Gender = "Female",
            ActivityLevel = ActivityLevel.Rookie,
            Goal = Goal.GainWeight
        });
        await db.SaveChangesAsync();

        var service = new FitnessService(db);
        var result = await service.CalculateAsync(new CalculateRequest { UserId = 2 });

        // BMR = 600 + 1031.25 - 125 - 161 = 1345.25
        // TDEE = 1345.25 * 1.2 = 1614.3
        // Target = 1614.3 + 300 = 1914.3 -> Normal
        result.IsSuccess.Should().BeTrue();
        result.Value!.Bmr.Should().BeApproximately(1345.25, 0.01);
        result.Value.Tdee.Should().BeApproximately(1614.3, 0.01);
        result.Value.CalorieTarget.Should().BeApproximately(1914.3, 0.01);
        result.Value.Status.Should().Be("Normal");
    }

    [Fact]
    public async Task CalculateAsync_LowTarget_ShouldClassifyAsWeak()
    {
        await using var db = CreateDbContext();
        db.UserFitnessStats.Add(new UserFitnessStats
        {
            Id = 3,
            Weight = 50,
            Height = 155,
            Age = 30,
            Gender = "Female",
            ActivityLevel = ActivityLevel.Rookie,
            Goal = Goal.LoseWeight
        });
        await db.SaveChangesAsync();

        var service = new FitnessService(db);
        var result = await service.CalculateAsync(new CalculateRequest { UserId = 3 });

        result.IsSuccess.Should().BeTrue();
        result.Value!.CalorieTarget.Should().BeLessOrEqualTo(1800);
        result.Value.Status.Should().Be("Weak");
    }
}
