using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shared.Events;
using Shared.Infrastructure.Messaging;
using Shared.Results;
using UserProfileService.Application.Abstractions;
using UserProfileService.Application.Dtos;
using UserProfileService.Application.Validation;
using UserProfileService.Domain.Entities;
using UserProfileService.Infrastructure.Persistence;

namespace UserProfileService.Infrastructure.Services;

public sealed class UserProfileAppService : IUserProfileService
{
    private readonly UserProfileDbContext _dbContext;
    private readonly IUserProfileCache _cache;
    private readonly IAvatarStorageService _avatarStorage;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<UserProfileAppService> _logger;

    public UserProfileAppService(
        UserProfileDbContext dbContext,
        IUserProfileCache cache,
        IAvatarStorageService avatarStorage,
        IPublishEndpoint publishEndpoint,
        ILogger<UserProfileAppService> logger)
    {
        _dbContext = dbContext;
        _cache = cache;
        _avatarStorage = avatarStorage;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task<Result<UserProfileDto>> GetProfileAsync(long userId, CancellationToken ct = default)
    {
        var cached = await _cache.GetAsync(userId, ct);
        if (cached is not null)
            return Result<UserProfileDto>.Success(cached);

        var profile = await _dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, ct);

        if (profile is null)
            return Result<UserProfileDto>.NotFound("User profile not found.");

        var dto = MapProfile(profile);
        await _cache.SetAsync(dto, ct);
        return Result<UserProfileDto>.Success(dto);
    }

    public async Task<Result<UserProfileDto>> UpdateProfileAsync(
        long userId,
        UpdateProfileRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.DisplayName))
            return Result<UserProfileDto>.Validation("DisplayName is required.");

        if (request.HeightCm is <= 0 or > 300)
            return Result<UserProfileDto>.Validation("HeightCm must be between 1 and 300.");

        if (request.WeightKg is < 40 or > 200)
            return Result<UserProfileDto>.Validation("WeightKg must be between 40 and 200.");

        var profile = await _dbContext.UserProfiles
            .FirstOrDefaultAsync(x => x.UserId == userId, ct);

        if (profile is null)
        {
            profile = new UserProfile
            {
                UserId = userId,
                DisplayName = request.DisplayName.Trim(),
                Settings = new UserSettings { UserId = userId }
            };
            _dbContext.UserProfiles.Add(profile);
        }

        var wasCompleted = profile.IsProfileCompleted;
        profile.DisplayName = request.DisplayName.Trim();
        profile.Bio = request.Bio?.Trim();
        profile.Gender = request.Gender?.Trim();
        profile.DateOfBirth = request.DateOfBirth;
        profile.HeightCm = request.HeightCm;
        profile.WeightKg = request.WeightKg;
        profile.IsProfileCompleted = true;
        profile.UpdatedAtUtc = DateTime.UtcNow;

        if (!wasCompleted)
        {
            var completedEvent = ProfileCompletedEvent.Create(
                profile.UserId,
                profile.DisplayName,
                profile.Gender,
                profile.DateOfBirth,
                profile.HeightCm,
                profile.WeightKg,
                CorrelationContext.Current);

            await _publishEndpoint.Publish(completedEvent, ct);
            _logger.LogInformation("Publishing ProfileCompletedEvent for user {UserId}", userId);
        }

        await _dbContext.SaveChangesAsync(ct);
        await _cache.InvalidateAsync(userId, ct);

        return Result<UserProfileDto>.Success(MapProfile(profile));
    }

    public async Task<Result<ProfilePictureUploadResult>> UploadProfilePictureAsync(
        long userId,
        Stream content,
        string fileName,
        string contentType,
        long fileSizeBytes,
        CancellationToken ct = default)
    {
        var validation = ProfileValidationRules.ValidateAvatar(fileName, contentType, fileSizeBytes);
        if (!validation.IsValid)
            return Result<ProfilePictureUploadResult>.Validation(validation.Error!);

        var profile = await _dbContext.UserProfiles
            .FirstOrDefaultAsync(x => x.UserId == userId, ct);

        if (profile is null)
            return Result<ProfilePictureUploadResult>.NotFound("User profile not found.");

        var avatarUrl = await _avatarStorage.SaveAvatarAsync(userId, content, validation.NormalizedExtension, ct);
        profile.AvatarUrl = avatarUrl;
        profile.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(ct);
        await _cache.InvalidateAsync(userId, ct);

        return Result<ProfilePictureUploadResult>.Success(
            new ProfilePictureUploadResult(avatarUrl, fileSizeBytes, contentType));
    }

    public async Task<Result<UserSettingsDto>> GetSettingsAsync(long userId, CancellationToken ct = default)
    {
        var settings = await _dbContext.UserSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, ct);

        if (settings is null)
            return Result<UserSettingsDto>.NotFound("User settings not found.");

        return Result<UserSettingsDto>.Success(MapSettings(settings));
    }

    public async Task<Result<UserSettingsDto>> PatchSettingsAsync(
        long userId,
        PatchSettingsRequest request,
        CancellationToken ct = default)
    {
        if (!ProfileValidationRules.IsValidUnitSystem(request.PreferredUnitSystem))
            return Result<UserSettingsDto>.Validation("PreferredUnitSystem must be 'Metric' or 'Imperial'.");

        var settings = await _dbContext.UserSettings
            .FirstOrDefaultAsync(x => x.UserId == userId, ct);

        if (settings is null)
            return Result<UserSettingsDto>.NotFound("User settings not found.");

        // PATCH semantics: only update fields explicitly supplied (non-null)
        if (request.PreferredUnitSystem is not null)
            settings.PreferredUnitSystem = request.PreferredUnitSystem;

        if (request.Language is not null)
            settings.Language = request.Language.Trim();

        if (request.PushNotificationsEnabled.HasValue)
            settings.PushNotificationsEnabled = request.PushNotificationsEnabled.Value;

        if (request.EmailNotificationsEnabled.HasValue)
            settings.EmailNotificationsEnabled = request.EmailNotificationsEnabled.Value;

        if (request.WorkoutRemindersEnabled.HasValue)
            settings.WorkoutRemindersEnabled = request.WorkoutRemindersEnabled.Value;

        if (request.DarkModeEnabled.HasValue)
            settings.DarkModeEnabled = request.DarkModeEnabled.Value;

        settings.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(ct);

        return Result<UserSettingsDto>.Success(MapSettings(settings));
    }

    private static UserProfileDto MapProfile(UserProfile p) => new(
        p.UserId,
        p.Email,
        p.DisplayName,
        p.Bio,
        p.Gender,
        p.DateOfBirth,
        p.HeightCm,
        p.WeightKg,
        p.AvatarUrl,
        p.IsPremiumCached,
        p.SubscriptionTierCached,
        p.IsProfileCompleted,
        p.UpdatedAtUtc);

    private static UserSettingsDto MapSettings(UserSettings s) => new(
        s.UserId,
        s.PreferredUnitSystem,
        s.Language,
        s.PushNotificationsEnabled,
        s.EmailNotificationsEnabled,
        s.WorkoutRemindersEnabled,
        s.DarkModeEnabled,
        s.UpdatedAtUtc);
}
