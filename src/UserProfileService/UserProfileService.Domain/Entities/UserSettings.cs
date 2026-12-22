namespace UserProfileService.Domain.Entities;

public sealed class UserSettings
{
    public long UserId { get; set; }
    public string PreferredUnitSystem { get; set; } = "Metric";
    public string Language { get; set; } = "en";
    public bool PushNotificationsEnabled { get; set; } = true;
    public bool EmailNotificationsEnabled { get; set; } = true;
    public bool WorkoutRemindersEnabled { get; set; } = true;
    public bool DarkModeEnabled { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public UserProfile? Profile { get; set; }
}
