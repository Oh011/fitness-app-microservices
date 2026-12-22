using Shared.Results;
using UserProfileService.Application.Dtos;

namespace UserProfileService.Application.Abstractions;

public interface IUserProfileService
{
    Task<Result<UserProfileDto>> GetProfileAsync(long userId, CancellationToken ct = default);
    Task<Result<UserProfileDto>> UpdateProfileAsync(long userId, UpdateProfileRequest request, CancellationToken ct = default);
    Task<Result<ProfilePictureUploadResult>> UploadProfilePictureAsync(
        long userId,
        Stream content,
        string fileName,
        string contentType,
        long fileSizeBytes,
        CancellationToken ct = default);

    Task<Result<UserSettingsDto>> GetSettingsAsync(long userId, CancellationToken ct = default);
    Task<Result<UserSettingsDto>> PatchSettingsAsync(long userId, PatchSettingsRequest request, CancellationToken ct = default);
}

public interface IUserProfileCache
{
    Task<UserProfileDto?> GetAsync(long userId, CancellationToken ct = default);
    Task SetAsync(UserProfileDto profile, CancellationToken ct = default);
    Task InvalidateAsync(long userId, CancellationToken ct = default);
}

public interface IAvatarStorageService
{
    Task<string> SaveAvatarAsync(long userId, Stream content, string extension, CancellationToken ct = default);
}
