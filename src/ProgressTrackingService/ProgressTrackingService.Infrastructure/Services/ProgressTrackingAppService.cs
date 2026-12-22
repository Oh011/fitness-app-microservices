using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProgressTrackingService.Application.Abstractions;
using ProgressTrackingService.Application.Dtos;
using ProgressTrackingService.Application.Rules;
using ProgressTrackingService.Domain.Entities;
using ProgressTrackingService.Infrastructure.Persistence;
using Shared.Events;
using Shared.Infrastructure.Messaging;
using Shared.Results;

namespace ProgressTrackingService.Infrastructure.Services;

public sealed class ProgressTrackingAppService : IProgressTrackingService
{
    private readonly ProgressTrackingDbContext _dbContext;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<ProgressTrackingAppService> _logger;

    public ProgressTrackingAppService(
        ProgressTrackingDbContext dbContext,
        IPublishEndpoint publishEndpoint,
        ILogger<ProgressTrackingAppService> logger)
    {
        _dbContext = dbContext;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task<Result<LogWorkoutResponse>> LogWorkoutAsync(
        long userId,
        LogWorkoutRequest request,
        CancellationToken ct = default)
    {
        if (request.WorkoutId == Guid.Empty)
            return Result<LogWorkoutResponse>.Validation("WorkoutId is required.");

        if (request.DurationMinutes <= 0)
            return Result<LogWorkoutResponse>.Validation("DurationMinutes must be greater than zero.");

        if (request.CaloriesBurned < 0)
            return Result<LogWorkoutResponse>.Validation("CaloriesBurned cannot be negative.");

        var completedAt = request.CompletedAtUtc ?? DateTime.UtcNow;

        var log = new WorkoutLog
        {
            UserId = userId,
            WorkoutId = request.WorkoutId,
            SessionId = request.SessionId,
            DurationMinutes = request.DurationMinutes,
            CaloriesBurned = request.CaloriesBurned,
            CompletedAtUtc = completedAt
        };
        _dbContext.WorkoutLogs.Add(log);

        var stats = await _dbContext.UserProgressStats
            .FirstOrDefaultAsync(x => x.UserId == userId, ct);

        if (stats is null)
        {
            stats = new UserProgressStats { UserId = userId };
            _dbContext.UserProgressStats.Add(stats);
        }

        stats.RecordWorkout(request.DurationMinutes, request.CaloriesBurned, completedAt);

        var existingCodes = (await _dbContext.UserAchievements
            .Where(x => x.UserId == userId)
            .Select(x => x.AchievementCode)
            .ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var newlyUnlockedDefs = ProgressRules.EvaluateNewAchievements(stats, existingCodes);
        var newlyUnlockedDtos = new List<UserAchievementDto>();

        foreach (var def in newlyUnlockedDefs)
        {
            var achievement = new UserAchievement
            {
                UserId = userId,
                AchievementCode = def.Code,
                Title = def.Title,
                Description = def.Description,
                EarnedAtUtc = DateTime.UtcNow
            };
            _dbContext.UserAchievements.Add(achievement);
            newlyUnlockedDtos.Add(MapAchievement(achievement));

            var evt = AchievementEarnedEvent.Create(
                userId,
                def.Code,
                def.Title,
                def.Description,
                CorrelationContext.Current);

            await _publishEndpoint.Publish(evt, ct);
            _logger.LogInformation("Publishing AchievementEarnedEvent {Code} for user {UserId}", def.Code, userId);
        }

        await _dbContext.SaveChangesAsync(ct);

        var response = new LogWorkoutResponse(
            MapWorkoutLog(log),
            MapStats(stats),
            newlyUnlockedDtos);

        return Result<LogWorkoutResponse>.Created(response, "Workout progress recorded.");
    }

    public async Task<Result<WeightEntryDto>> LogWeightAsync(
        long userId,
        LogWeightRequest request,
        CancellationToken ct = default)
    {
        if (!ProgressRules.IsValidWeight(request.WeightKg))
            return Result<WeightEntryDto>.Validation($"WeightKg must be between {ProgressRules.MinWeightKg} and {ProgressRules.MaxWeightKg} kg.");

        var recordedAt = request.RecordedAtUtc ?? DateTime.UtcNow;

        var stats = await _dbContext.UserProgressStats
            .FirstOrDefaultAsync(x => x.UserId == userId, ct);

        if (stats is null)
        {
            stats = new UserProgressStats { UserId = userId };
            _dbContext.UserProgressStats.Add(stats);
        }

        var previousWeight = stats.LatestWeightKg;
        stats.LatestWeightKg = request.WeightKg;
        stats.UpdatedAtUtc = DateTime.UtcNow;

        var entry = new WeightEntry
        {
            UserId = userId,
            WeightKg = request.WeightKg,
            Notes = request.Notes?.Trim(),
            RecordedAtUtc = recordedAt
        };
        _dbContext.WeightEntries.Add(entry);

        var weightEvent = WeightUpdatedEvent.Create(
            userId,
            entry.WeightKg,
            previousWeight,
            recordedAt,
            CorrelationContext.Current);

        await _publishEndpoint.Publish(weightEvent, ct);
        await _dbContext.SaveChangesAsync(ct);

        _logger.LogInformation("Published WeightUpdatedEvent for user {UserId}: {WeightKg}kg", userId, entry.WeightKg);

        return Result<WeightEntryDto>.Created(MapWeightEntry(entry), "Weight entry recorded.");
    }

    public async Task<Result<ProgressOverviewDto>> GetProgressAsync(long userId, CancellationToken ct = default)
    {
        var stats = await _dbContext.UserProgressStats
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, ct)
            ?? new UserProgressStats { UserId = userId };

        var workouts = await _dbContext.WorkoutLogs
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CompletedAtUtc)
            .Take(20)
            .Select(x => MapWorkoutLog(x))
            .ToListAsync(ct);

        var weights = await _dbContext.WeightEntries
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.RecordedAtUtc)
            .Take(20)
            .Select(x => MapWeightEntry(x))
            .ToListAsync(ct);

        var achievements = await _dbContext.UserAchievements
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.EarnedAtUtc)
            .Select(x => MapAchievement(x))
            .ToListAsync(ct);

        return Result<ProgressOverviewDto>.Success(
            new ProgressOverviewDto(MapStats(stats), workouts, weights, achievements));
    }

    public async Task<Result<IReadOnlyList<WeightEntryDto>>> GetWeightHistoryAsync(long userId, CancellationToken ct = default)
    {
        var entries = await _dbContext.WeightEntries
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.RecordedAtUtc)
            .ToListAsync(ct);

        return Result<IReadOnlyList<WeightEntryDto>>.Success(entries.Select(MapWeightEntry).ToList());
    }

    public async Task<Result<IReadOnlyList<UserAchievementDto>>> GetAchievementsAsync(long userId, CancellationToken ct = default)
    {
        var achievements = await _dbContext.UserAchievements
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.EarnedAtUtc)
            .ToListAsync(ct);

        return Result<IReadOnlyList<UserAchievementDto>>.Success(achievements.Select(MapAchievement).ToList());
    }

    public async Task<Result<ProgressStatsDto>> GetStatsAsync(long userId, CancellationToken ct = default)
    {
        var stats = await _dbContext.UserProgressStats
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, ct)
            ?? new UserProgressStats { UserId = userId };

        return Result<ProgressStatsDto>.Success(MapStats(stats));
    }

    private static WorkoutLogDto MapWorkoutLog(WorkoutLog w)
        => new(w.Id, w.UserId, w.WorkoutId, w.SessionId, w.DurationMinutes, w.CaloriesBurned, w.CompletedAtUtc);

    private static WeightEntryDto MapWeightEntry(WeightEntry e)
        => new(e.Id, e.UserId, e.WeightKg, e.Notes, e.RecordedAtUtc);

    private static UserAchievementDto MapAchievement(UserAchievement a)
        => new(a.AchievementCode, a.Title, a.Description, a.EarnedAtUtc);

    private static ProgressStatsDto MapStats(UserProgressStats s)
        => new(s.UserId, s.TotalWorkoutsCompleted, s.TotalMinutesTrained, s.TotalCaloriesBurned,
            s.CurrentStreakDays, s.LongestStreakDays, s.LastWorkoutDateUtc, s.LatestWeightKg, s.UpdatedAtUtc);
}
