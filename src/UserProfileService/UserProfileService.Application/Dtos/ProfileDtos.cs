namespace UserProfileService.Application.Dtos;

public sealed record UserProfileDto(
    long UserId,
    string Email,
    string DisplayName,
    string? Bio,
    string? Gender,
    DateOnly? DateOfBirth,
    double? HeightCm,
    double? WeightKg,
    string? AvatarUrl,
    bool IsPremiumCached,
    string SubscriptionTierCached,
    bool IsProfileCompleted,
    DateTime UpdatedAtUtc);

public sealed record UpdateProfileRequest(
    string DisplayName,
    string? Bio,
    string? Gender,
    DateOnly? DateOfBirth,
    double? HeightCm,
    double? WeightKg);

public sealed record UserSettingsDto(
    long UserId,
    string PreferredUnitSystem,
    string Language,
    bool PushNotificationsEnabled,
    bool EmailNotificationsEnabled,
    bool WorkoutRemindersEnabled,
    bool DarkModeEnabled,
    DateTime UpdatedAtUtc);

/// <summary>
/// Partial update (PATCH-style) request where null fields leave existing values untouched.
/// </summary>
public sealed record PatchSettingsRequest(
    string? PreferredUnitSystem,
    string? Language,
    bool? PushNotificationsEnabled,
    bool? EmailNotificationsEnabled,
    bool? WorkoutRemindersEnabled,
    bool? DarkModeEnabled);

public sealed record ProfilePictureUploadResult(string AvatarUrl, long FileSizeBytes, string ContentType);
