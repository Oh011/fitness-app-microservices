using System.Security.Claims;
using System.Text.Json;
using ApiGateway.Options;
using ApiGateway.RateLimiting;
using Microsoft.Extensions.Options;
using Shared.Constants;
using Shared.Errors;

namespace ApiGateway.Middleware;

/// <summary>
/// Enforces per-tier sliding-window rate limits (Anonymous: 50/hr, Free: 500/hr, Premium: 2000/hr).
/// Uses Redis tier cache first so subscription upgrades take effect immediately without re-login.
/// </summary>
public sealed class SlidingWindowRateLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IRateLimitStore _store;
    private readonly ISubscriptionTierCache _tierCache;
    private readonly RateLimitingOptions _options;

    public SlidingWindowRateLimitMiddleware(
        RequestDelegate next,
        IRateLimitStore store,
        ISubscriptionTierCache tierCache,
        IOptions<RateLimitingOptions> options)
    {
        _next = next;
        _store = store;
        _tierCache = tierCache;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/health"))
        {
            await _next(context);
            return;
        }

        var (key, limit, tier) = await ResolveQuotaAsync(context);
        var window = TimeSpan.FromSeconds(Math.Max(1, _options.WindowSeconds));

        var decision = await _store.CheckAndIncrementAsync(key, limit, window, context.RequestAborted);

        context.Response.Headers["X-RateLimit-Tier"] = tier;
        context.Response.Headers["X-RateLimit-Limit"] = decision.Limit.ToString();
        context.Response.Headers["X-RateLimit-Remaining"] = decision.Remaining.ToString();

        if (!decision.IsAllowed)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers["Retry-After"] = decision.RetryAfterSeconds.ToString();
            context.Response.ContentType = "application/json";

            var body = new
            {
                success = false,
                statusCode = StatusCodes.Status429TooManyRequests,
                errorCode = ErrorCodes.RateLimitExceeded,
                message = $"Rate limit exceeded for tier '{tier}'. Retry after {decision.RetryAfterSeconds} seconds.",
                timeStamp = DateTime.UtcNow
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(body), context.RequestAborted);
            return;
        }

        await _next(context);
    }

    private async Task<(string Key, int Limit, string Tier)> ResolveQuotaAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var userIdClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                              ?? context.User.FindFirstValue("sub");

            if (long.TryParse(userIdClaim, out var userId))
            {
                var cachedTier = await _tierCache.GetTierAsync(userId, context.RequestAborted);
                var claimTier = context.User.FindFirstValue("subscription_tier")
                                ?? context.User.FindFirstValue("tier");
                var effectiveTier = cachedTier ?? SubscriptionTiers.Normalize(claimTier);

                var limit = string.Equals(effectiveTier, SubscriptionTiers.Premium, StringComparison.OrdinalIgnoreCase)
                    ? _options.PremiumPerHour
                    : _options.FreePerHour;

                return (CacheKeys.RateLimitUser(userId, effectiveTier), limit, effectiveTier);
            }
        }

        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return (CacheKeys.RateLimitAnonymous(ip), _options.AnonymousPerHour, "Anonymous");
    }
}
