namespace ProgressTrackingService.Application.Dtos;

public sealed record LogWorkoutRequest(
    Guid WorkoutId,
    Guid? SessionId,
    int DurationMinutes,
    int CaloriesBurned,
    DateTime? CompletedAtUtc = null);

public sealed record LogWeightRequest(
    double WeightKg,
    string? Notes = null,
    DateTime? RecordedAtUtc = null);

public sealed record WorkoutLogDto(
    Guid Id,
    long UserId,
    Guid WorkoutId,
    Guid? SessionId,
    int DurationMinutes,
    int CaloriesBurned,
    DateTime CompletedAtUtc);

public sealed record WeightEntryDto(
    Guid Id,
    long UserId,
    double WeightKg,
    string? Notes,
    DateTime RecordedAtUtc);

public sealed record UserAchievementDto(
    string AchievementCode,
    string Title,
    string Description,
    DateTime EarnedAtUtc);

public sealed record ProgressStatsDto(
    long UserId,
    int TotalWorkoutsCompleted,
    int TotalMinutesTrained,
    int TotalCaloriesBurned,
    int CurrentStreakDays,
    int LongestStreakDays,
    DateOnly? LastWorkoutDateUtc,
    double? LatestWeightKg,
    DateTime UpdatedAtUtc);

public sealed record LogWorkoutResponse(
    WorkoutLogDto WorkoutLog,
    ProgressStatsDto Stats,
    IReadOnlyList<UserAchievementDto> NewlyUnlockedAchievements);

public sealed record ProgressOverviewDto(
    ProgressStatsDto Stats,
    IReadOnlyList<WorkoutLogDto> RecentWorkouts,
    IReadOnlyList<WeightEntryDto> RecentWeights,
    IReadOnlyList<UserAchievementDto> Achievements);
