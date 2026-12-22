using StackExchange.Redis;

namespace ApiGateway.RateLimiting;

/// <summary>
/// Atomic Redis sorted-set sliding-window rate limiter evaluated via Lua script.
/// </summary>
public sealed class RedisSlidingWindowRateLimitStore : IRateLimitStore
{
    private const string SlidingWindowLuaScript = """
        local key = KEYS[1]
        local now = tonumber(ARGV[1])
        local window_ms = tonumber(ARGV[2])
        local limit = tonumber(ARGV[3])
        local member = ARGV[4]

        redis.call('ZREMRANGEBYSCORE', key, 0, now - window_ms)
        local count = redis.call('ZCARD', key)

        if count >= limit then
            local oldest = redis.call('ZRANGE', key, 0, 0, 'WITHSCORES')
            local retry_after_ms = window_ms
            if #oldest >= 2 then
                retry_after_ms = math.max(1000, (tonumber(oldest[2]) + window_ms) - now)
            end
            return { 0, 0, math.ceil(retry_after_ms / 1000) }
        end

        redis.call('ZADD', key, now, member)
        redis.call('PEXPIRE', key, window_ms)
        local remaining = math.max(0, limit - (count + 1))
        return { 1, remaining, 0 }
        """;

    private readonly IConnectionMultiplexer _connectionMultiplexer;
    private readonly ILogger<RedisSlidingWindowRateLimitStore> _logger;
    private readonly InMemorySlidingWindowRateLimitStore _fallback;
    private readonly bool _useFallback;

    public RedisSlidingWindowRateLimitStore(
        IConnectionMultiplexer connectionMultiplexer,
        ILogger<RedisSlidingWindowRateLimitStore> logger,
        InMemorySlidingWindowRateLimitStore fallback,
        bool useFallback = true)
    {
        _connectionMultiplexer = connectionMultiplexer;
        _logger = logger;
        _fallback = fallback;
        _useFallback = useFallback;
    }

    public async Task<RateLimitDecision> CheckAndIncrementAsync(
        string key,
        int limit,
        TimeSpan window,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _connectionMultiplexer.GetDatabase();
            var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var windowMs = (long)window.TotalMilliseconds;
            var member = $"{nowMs}:{Guid.NewGuid():N}";

            var rawResult = await db.ScriptEvaluateAsync(
                SlidingWindowLuaScript,
                [(RedisKey)key],
                [nowMs, windowMs, limit, member]);

            var result = (RedisResult[])rawResult!;
            if (result is not { Length: >= 3 })
                throw new InvalidOperationException("Unexpected Redis Lua script response.");

            var allowed = (int)result[0] == 1;
            var remaining = (int)result[1];
            var retryAfter = (int)result[2];

            return new RateLimitDecision(allowed, limit, remaining, retryAfter);
        }
        catch (Exception ex) when (_useFallback)
        {
            _logger.LogWarning(ex, "Redis rate limiter unavailable for key {RateLimitKey}; falling back to in-memory window.", key);
            return await _fallback.CheckAndIncrementAsync(key, limit, window, cancellationToken);
        }
    }
}
