namespace ApiGateway.RateLimiting;

public sealed record RateLimitDecision(
    bool IsAllowed,
    int Limit,
    int Remaining,
    int RetryAfterSeconds);

public interface IRateLimitStore
{
    Task<RateLimitDecision> CheckAndIncrementAsync(
        string key,
        int limit,
        TimeSpan window,
        CancellationToken cancellationToken = default);
}
