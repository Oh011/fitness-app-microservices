using System.Security.Claims;
using ApiGateway.RateLimiting;
using Shared.Constants;

namespace ApiGateway.Middleware;

/// <summary>
/// Strips spoofable client-supplied <c>X-User-*</c>/<c>X-Subscription-Tier</c> headers
/// and mints trusted headers from the validated JWT principal (and cached subscription tier).
/// </summary>
public sealed class TrustedIdentityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ISubscriptionTierCache _tierCache;

    public TrustedIdentityHeadersMiddleware(RequestDelegate next, ISubscriptionTierCache tierCache)
    {
        _next = next;
        _tierCache = tierCache;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Request.Headers.Remove(ServiceHeaders.UserId);
        context.Request.Headers.Remove(ServiceHeaders.UserRole);
        context.Request.Headers.Remove(ServiceHeaders.SubscriptionTier);

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var userIdClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                              ?? context.User.FindFirstValue("sub");

            if (long.TryParse(userIdClaim, out var userId))
            {
                context.Request.Headers[ServiceHeaders.UserId] = userId.ToString();

                var cachedTier = await _tierCache.GetTierAsync(userId, context.RequestAborted);
                var claimTier = context.User.FindFirstValue("subscription_tier")
                                ?? context.User.FindFirstValue("tier");
                context.Request.Headers[ServiceHeaders.SubscriptionTier] =
                    cachedTier ?? SubscriptionTiers.Normalize(claimTier);
            }

            var role = context.User.FindFirstValue(ClaimTypes.Role);
            if (!string.IsNullOrWhiteSpace(role))
            {
                context.Request.Headers[ServiceHeaders.UserRole] = role;
            }
        }

        await _next(context);
    }
}
