using System.Collections.Concurrent;

namespace ApiGateway.RateLimiting;

/// <summary>
/// Thread-safe in-memory sliding-window store used for unit tests or Redis outage fallback.
/// </summary>
public sealed class InMemorySlidingWindowRateLimitStore : IRateLimitStore
{
    private sealed class Bucket
    {
        public readonly object Sync = new();
        public readonly Queue<long> TimestampsMs = new();
    }

    private readonly ConcurrentDictionary<string, Bucket> _buckets = new();
    private readonly Func<DateTimeOffset> _utcNow;

    public InMemorySlidingWindowRateLimitStore(Func<DateTimeOffset>? utcNow = null)
    {
        _utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);
    }

    public Task<RateLimitDecision> CheckAndIncrementAsync(
        string key,
        int limit,
        TimeSpan window,
        CancellationToken cancellationToken = default)
    {
        var bucket = _buckets.GetOrAdd(key, _ => new Bucket());
        var nowMs = _utcNow().ToUnixTimeMilliseconds();
        var windowMs = (long)window.TotalMilliseconds;
        var cutoffMs = nowMs - windowMs;

        lock (bucket.Sync)
        {
            while (bucket.TimestampsMs.Count > 0 && bucket.TimestampsMs.Peek() <= cutoffMs)
            {
                bucket.TimestampsMs.Dequeue();
            }

            if (bucket.TimestampsMs.Count >= limit)
            {
                var oldestMs = bucket.TimestampsMs.Peek();
                var retryAfterSeconds = (int)Math.Ceiling(Math.Max(1000, oldestMs + windowMs - nowMs) / 1000.0);
                return Task.FromResult(new RateLimitDecision(false, limit, 0, retryAfterSeconds));
            }

            bucket.TimestampsMs.Enqueue(nowMs);
            var remaining = Math.Max(0, limit - bucket.TimestampsMs.Count);
            return Task.FromResult(new RateLimitDecision(true, limit, remaining, 0));
        }
    }
}
