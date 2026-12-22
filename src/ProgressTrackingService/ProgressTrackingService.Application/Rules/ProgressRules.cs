using ProgressTrackingService.Domain.Entities;

namespace ProgressTrackingService.Application.Rules;

public static class ProgressRules
{
    public const double MinWeightKg = 40.0;
    public const double MaxWeightKg = 200.0;

    public static bool IsValidWeight(double weightKg)
        => weightKg >= MinWeightKg && weightKg <= MaxWeightKg;

    public static readonly IReadOnlyList<AchievementDefinition> Catalog =
    [
        new AchievementDefinition
        {
            Code = "FIRST_WORKOUT",
            Title = "First Step",
            Description = "Complete your very first workout.",
            RequiredWorkouts = 1
        },
        new AchievementDefinition
        {
            Code = "WORKOUTS_5",
            Title = "Getting Consistent",
            Description = "Complete 5 workouts.",
            RequiredWorkouts = 5
        },
        new AchievementDefinition
        {
            Code = "WORKOUTS_10",
            Title = "Double Digits",
            Description = "Complete 10 workouts.",
            RequiredWorkouts = 10
        },
        new AchievementDefinition
        {
            Code = "STREAK_3",
            Title = "3-Day Streak",
            Description = "Work out 3 consecutive days.",
            RequiredStreakDays = 3
        },
        new AchievementDefinition
        {
            Code = "STREAK_7",
            Title = "7-Day Warrior",
            Description = "Work out 7 consecutive days.",
            RequiredStreakDays = 7
        }
    ];

    public static IReadOnlyList<AchievementDefinition> EvaluateNewAchievements(
        UserProgressStats stats,
        ISet<string> alreadyEarnedCodes)
    {
        var unlocked = new List<AchievementDefinition>();
        foreach (var def in Catalog)
        {
            if (alreadyEarnedCodes.Contains(def.Code))
                continue;

            var meetsWorkouts = def.RequiredWorkouts > 0 && stats.TotalWorkoutsCompleted >= def.RequiredWorkouts;
            var meetsStreak = def.RequiredStreakDays > 0 && stats.CurrentStreakDays >= def.RequiredStreakDays;

            if (meetsWorkouts || meetsStreak)
                unlocked.Add(def);
        }

        return unlocked;
    }
}
