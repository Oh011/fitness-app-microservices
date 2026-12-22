namespace ProgressTrackingService.Domain.Entities;

public sealed class WorkoutLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long UserId { get; set; }
    public Guid WorkoutId { get; set; }
    public Guid? SessionId { get; set; }
    public int DurationMinutes { get; set; }
    public int CaloriesBurned { get; set; }
    public DateTime CompletedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WeightEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long UserId { get; set; }
    public double WeightKg { get; set; }
    public string? Notes { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class UserProgressStats
{
    public long UserId { get; set; }
    public int TotalWorkoutsCompleted { get; set; }
    public int TotalMinutesTrained { get; set; }
    public int TotalCaloriesBurned { get; set; }
    public int CurrentStreakDays { get; set; }
    public int LongestStreakDays { get; set; }
    public DateOnly? LastWorkoutDateUtc { get; set; }
    public double? LatestWeightKg { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Updates workout totals and streak counters deterministically from the workout date (UTC).
    /// </summary>
    public void RecordWorkout(int durationMinutes, int caloriesBurned, DateTime completedAtUtc)
    {
        var workoutDate = DateOnly.FromDateTime(completedAtUtc);
        TotalWorkoutsCompleted++;
        TotalMinutesTrained += Math.Max(0, durationMinutes);
        TotalCaloriesBurned += Math.Max(0, caloriesBurned);

        if (LastWorkoutDateUtc is null)
        {
            CurrentStreakDays = 1;
        }
        else if (workoutDate == LastWorkoutDateUtc.Value)
        {
            // Multiple workouts on the same day keep the streak unchanged.
        }
        else if (workoutDate == LastWorkoutDateUtc.Value.AddDays(1))
        {
            CurrentStreakDays++;
        }
        else if (workoutDate > LastWorkoutDateUtc.Value.AddDays(1))
        {
            CurrentStreakDays = 1;
        }

        if (CurrentStreakDays > LongestStreakDays)
            LongestStreakDays = CurrentStreakDays;

        if (LastWorkoutDateUtc is null || workoutDate > LastWorkoutDateUtc.Value)
            LastWorkoutDateUtc = workoutDate;

        UpdatedAtUtc = DateTime.UtcNow;
    }
}

public sealed class AchievementDefinition
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int RequiredWorkouts { get; set; }
    public int RequiredStreakDays { get; set; }
}

public sealed class UserAchievement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long UserId { get; set; }
    public string AchievementCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime EarnedAtUtc { get; set; } = DateTime.UtcNow;
}
