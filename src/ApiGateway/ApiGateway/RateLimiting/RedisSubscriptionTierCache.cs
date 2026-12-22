using Shared.Constants;
using StackExchange.Redis;

namespace ApiGateway.RateLimiting;

public interface ISubscriptionTierCache
{
    Task<string?> GetTierAsync(long userId, CancellationToken cancellationToken = default);
    Task SetTierAsync(long userId, string tier, TimeSpan? ttl = null, CancellationToken cancellationToken = default);
    Task InvalidateAsync(long userId, CancellationToken cancellationToken = default);
}

public sealed class RedisSubscriptionTierCache : ISubscriptionTierCache
{
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromHours(1);
    private readonly IConnectionMultiplexer _connectionMultiplexer;
    private readonly ILogger<RedisSubscriptionTierCache> _logger;

    public RedisSubscriptionTierCache(
        IConnectionMultiplexer connectionMultiplexer,
        ILogger<RedisSubscriptionTierCache> logger)
    {
        _connectionMultiplexer = connectionMultiplexer;
        _logger = logger;
    }

    public async Task<string?> GetTierAsync(long userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var value = await _connectionMultiplexer.GetDatabase()
                .StringGetAsync(CacheKeys.UserSubscriptionTier(userId));
            return value.HasValue ? SubscriptionTiers.Normalize(value.ToString()) : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to read cached subscription tier for user {UserId}", userId);
            return null;
        }
    }

    public async Task SetTierAsync(long userId, string tier, TimeSpan? ttl = null, CancellationToken cancellationToken = default)
    {
        try
        {
            await _connectionMultiplexer.GetDatabase().StringSetAsync(
                CacheKeys.UserSubscriptionTier(userId),
                SubscriptionTiers.Normalize(tier),
                ttl ?? DefaultTtl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cache subscription tier for user {UserId}", userId);
        }
    }

    public async Task InvalidateAsync(long userId, CancellationToken cancellationToken = default)
    {
        try
        {
            await _connectionMultiplexer.GetDatabase()
                .KeyDeleteAsync(CacheKeys.UserSubscriptionTier(userId));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to invalidate subscription tier cache for user {UserId}", userId);
        }
    }
}
