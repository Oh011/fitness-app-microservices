using System.Text.Json;
using Microsoft.Extensions.Logging;
using Shared.Constants;
using StackExchange.Redis;
using UserProfileService.Application.Abstractions;
using UserProfileService.Application.Dtos;

namespace UserProfileService.Infrastructure.Services;

public sealed class RedisUserProfileCache : IUserProfileCache
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(15);
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisUserProfileCache> _logger;

    public RedisUserProfileCache(IConnectionMultiplexer redis, ILogger<RedisUserProfileCache> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task<UserProfileDto?> GetAsync(long userId, CancellationToken ct = default)
    {
        try
        {
            var value = await _redis.GetDatabase().StringGetAsync(CacheKeys.UserProfile(userId));
            return value.HasValue ? JsonSerializer.Deserialize<UserProfileDto>(value.ToString()) : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis profile cache read failed for user {UserId}", userId);
            return null;
        }
    }

    public async Task SetAsync(UserProfileDto profile, CancellationToken ct = default)
    {
        try
        {
            var json = JsonSerializer.Serialize(profile);
            await _redis.GetDatabase().StringSetAsync(CacheKeys.UserProfile(profile.UserId), json, CacheTtl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis profile cache write failed for user {UserId}", profile.UserId);
        }
    }

    public async Task InvalidateAsync(long userId, CancellationToken ct = default)
    {
        try
        {
            await _redis.GetDatabase().KeyDeleteAsync(CacheKeys.UserProfile(userId));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis profile cache invalidation failed for user {UserId}", userId);
        }
    }
}

public sealed class LocalAvatarStorageService : IAvatarStorageService
{
    private readonly string _rootPath;

    public LocalAvatarStorageService(string? rootPath = null)
    {
        _rootPath = rootPath ?? Path.Combine(AppContext.BaseDirectory, "wwwroot", "avatars");
    }

    public async Task<string> SaveAvatarAsync(long userId, Stream content, string extension, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_rootPath);
        var fileName = $"user-{userId}-{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_rootPath, fileName);

        await using var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);
        await content.CopyToAsync(fs, ct);

        return $"/avatars/{fileName}";
    }
}
