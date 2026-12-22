namespace UserProfileService.Domain.Entities;

public sealed class UserProfile
{
    public long UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public double? HeightCm { get; set; }
    public double? WeightKg { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsPremiumCached { get; set; }
    public string SubscriptionTierCached { get; set; } = "Free";
    public bool IsProfileCompleted { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public UserSettings? Settings { get; set; }
}
