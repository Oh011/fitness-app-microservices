using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WorkoutService.Domain.Entities;
using WorkoutService.Domain.Enums;
using WorkoutService.Infrastructure.Persistence.Context;
using Xunit;

namespace WorkoutService.Tests;

public class WorkoutServiceTests
{
    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task StartWorkoutSession_ShouldBeIdempotent_WhenActiveSessionExists()
    {
        await using var db = CreateDbContext();
        var workout = new Workout
        {
            Id = Guid.NewGuid(),
            Name = "Full Body Blast",
            WorkoutCategory = WorkoutCategory.Strength,
            DifficultyLevel = DifficultyLevel.Beginner,
            DurationMinutes = 30,
            CaloriesBurnedEstimate = 280,
            IsActive = true
        };
        db.Workouts.Add(workout);
        await db.SaveChangesAsync();

        var service = new WorkoutService.Infrastructure.Services.WorkoutService(db);
        var userId = Guid.NewGuid();

        var first = await service.StartWorkoutSessionAsync(workout.Id, userId);
        var second = await service.StartWorkoutSessionAsync(workout.Id, userId);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        second.Value!.Id.Should().Be(first.Value!.Id);
        (await db.WorkoutSessions.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task GetWorkoutsByCategory_ShouldRejectInvalidCategory()
    {
        await using var db = CreateDbContext();
        var service = new WorkoutService.Infrastructure.Services.WorkoutService(db);

        var result = await service.GetWorkoutsByCategoryAsync("nonexistent-category");

        result.IsSuccess.Should().BeFalse();
    }
}
