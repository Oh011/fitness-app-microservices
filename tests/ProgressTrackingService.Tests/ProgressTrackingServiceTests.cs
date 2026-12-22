using FluentAssertions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ProgressTrackingService.Application.Dtos;
using ProgressTrackingService.Application.Rules;
using ProgressTrackingService.Domain.Entities;
using ProgressTrackingService.Infrastructure.Persistence;
using ProgressTrackingService.Infrastructure.Services;
using Shared.Events;
using Xunit;

namespace ProgressTrackingService.Tests;

public class ProgressTrackingServiceTests
{
    private static ProgressTrackingDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProgressTrackingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ProgressTrackingDbContext(options);
    }

    [Theory]
    [InlineData(39.9, false)]
    [InlineData(40.0, true)]
    [InlineData(78.5, true)]
    [InlineData(200.0, true)]
    [InlineData(200.1, false)]
    public void IsValidWeight_ShouldEnforceRange40To200Kg(double weight, bool expected)
    {
        ProgressRules.IsValidWeight(weight).Should().Be(expected);
    }

    [Fact]
    public void RecordWorkout_ShouldTrackStreaksCorrectlyAcrossDays()
    {
        var stats = new UserProgressStats { UserId = 1L };
        var day1 = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        stats.RecordWorkout(30, 250, day1);
        stats.CurrentStreakDays.Should().Be(1);
        stats.LongestStreakDays.Should().Be(1);

        // Same day workout keeps streak unchanged
        stats.RecordWorkout(20, 150, day1.AddHours(6));
        stats.CurrentStreakDays.Should().Be(1);
        stats.TotalWorkoutsCompleted.Should().Be(2);

        // Next consecutive day increments streak
        stats.RecordWorkout(40, 300, day1.AddDays(1));
        stats.CurrentStreakDays.Should().Be(2);
        stats.LongestStreakDays.Should().Be(2);

        // Gap of 2 days resets current streak but keeps longest
        stats.RecordWorkout(45, 350, day1.AddDays(3));
        stats.CurrentStreakDays.Should().Be(1);
        stats.LongestStreakDays.Should().Be(2);
    }

    [Fact]
    public async Task LogWorkout_ShouldUnlockFirstWorkoutAndStreak3_AndPublishEvents()
    {
        await using var db = CreateDbContext();
        var publisher = new Mock<IPublishEndpoint>();
        var service = new ProgressTrackingAppService(db, publisher.Object, NullLogger<ProgressTrackingAppService>.Instance);

        var start = new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);
        var r1 = await service.LogWorkoutAsync(42L, new LogWorkoutRequest(Guid.NewGuid(), null, 30, 200, start));
        var r2 = await service.LogWorkoutAsync(42L, new LogWorkoutRequest(Guid.NewGuid(), null, 35, 250, start.AddDays(1)));
        var r3 = await service.LogWorkoutAsync(42L, new LogWorkoutRequest(Guid.NewGuid(), null, 40, 300, start.AddDays(2)));

        r1.Value!.NewlyUnlockedAchievements.Should().ContainSingle(a => a.AchievementCode == "FIRST_WORKOUT");
        r2.Value!.NewlyUnlockedAchievements.Should().BeEmpty();
        r3.Value!.NewlyUnlockedAchievements.Should().ContainSingle(a => a.AchievementCode == "STREAK_3");

        publisher.Verify(p => p.Publish(It.Is<AchievementEarnedEvent>(e => e.UserId == 42L && e.AchievementCode == "FIRST_WORKOUT"), It.IsAny<CancellationToken>()), Times.Once);
        publisher.Verify(p => p.Publish(It.Is<AchievementEarnedEvent>(e => e.UserId == 42L && e.AchievementCode == "STREAK_3"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LogWeight_ShouldPublishWeightUpdatedEvent_WithPreviousWeight()
    {
        await using var db = CreateDbContext();
        var publisher = new Mock<IPublishEndpoint>();
        var service = new ProgressTrackingAppService(db, publisher.Object, NullLogger<ProgressTrackingAppService>.Instance);

        var invalid = await service.LogWeightAsync(9L, new LogWeightRequest(250));
        invalid.IsSuccess.Should().BeFalse();

        await service.LogWeightAsync(9L, new LogWeightRequest(82.0, "Baseline"));
        var second = await service.LogWeightAsync(9L, new LogWeightRequest(80.5, "Cut week 2"));

        second.IsSuccess.Should().BeTrue();
        second.Value!.WeightKg.Should().Be(80.5);

        publisher.Verify(
            p => p.Publish(
                It.Is<WeightUpdatedEvent>(e => e.UserId == 9L && e.WeightKg == 80.5 && e.PreviousWeightKg == 82.0),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
