using System.Net;
using System.Security.Claims;
using ApiGateway.Consumers;
using ApiGateway.Middleware;
using ApiGateway.Options;
using ApiGateway.RateLimiting;
using FluentAssertions;
using MassTransit;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Shared.Constants;
using Shared.Events;
using Xunit;

namespace ApiGateway.Tests;

public class GatewayRateLimitingAndConsumersTests
{
    [Fact]
    public async Task InMemorySlidingWindow_ShouldEnforceLimit_AndAllowAfterWindowSlides()
    {
        var now = DateTimeOffset.UtcNow;
        var store = new InMemorySlidingWindowRateLimitStore(() => now);
        var window = TimeSpan.FromHours(1);

        var d1 = await store.CheckAndIncrementAsync("rl:anon:1.1.1.1", 2, window);
        var d2 = await store.CheckAndIncrementAsync("rl:anon:1.1.1.1", 2, window);
        var d3 = await store.CheckAndIncrementAsync("rl:anon:1.1.1.1", 2, window);

        d1.IsAllowed.Should().BeTrue();
        d1.Remaining.Should().Be(1);
        d2.IsAllowed.Should().BeTrue();
        d2.Remaining.Should().Be(0);
        d3.IsAllowed.Should().BeFalse();
        d3.RetryAfterSeconds.Should().BeGreaterThan(0);

        // Advance past the 1-hour window
        now = now.AddMinutes(61);
        var d4 = await store.CheckAndIncrementAsync("rl:anon:1.1.1.1", 2, window);
        d4.IsAllowed.Should().BeTrue();
        d4.Remaining.Should().Be(1);
    }

    [Fact]
    public async Task RateLimitMiddleware_ShouldApplyTierFromCache_AndReturn429WhenExceeded()
    {
        var store = new InMemorySlidingWindowRateLimitStore();
        var tierCache = new Mock<ISubscriptionTierCache>();
        tierCache.Setup(c => c.GetTierAsync(10L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SubscriptionTiers.Free);

        var options = Microsoft.Extensions.Options.Options.Create(new RateLimitingOptions
        {
            AnonymousPerHour = 1,
            FreePerHour = 2,
            PremiumPerHour = 5,
            WindowSeconds = 3600
        });

        var middleware = new SlidingWindowRateLimitMiddleware(
            _ => Task.CompletedTask,
            store,
            tierCache.Object,
            options);

        HttpContext CreateUserContext()
        {
            var ctx = new DefaultHttpContext();
            ctx.Request.Path = "/api/workouts";
            ctx.Response.Body = new MemoryStream();
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "10"),
                new Claim("subscription_tier", "Free")
            ], "Bearer"));
            return ctx;
        }

        var c1 = CreateUserContext();
        await middleware.InvokeAsync(c1);
        c1.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        c1.Response.Headers["X-RateLimit-Tier"].ToString().Should().Be("Free");
        c1.Response.Headers["X-RateLimit-Limit"].ToString().Should().Be("2");

        var c2 = CreateUserContext();
        await middleware.InvokeAsync(c2);
        c2.Response.StatusCode.Should().Be(StatusCodes.Status200OK);

        var c3 = CreateUserContext();
        await middleware.InvokeAsync(c3);
        c3.Response.StatusCode.Should().Be(StatusCodes.Status429TooManyRequests);
        c3.Response.Headers["Retry-After"].ToString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task RateLimitMiddleware_ShouldImmediatelyGrantPremiumQuota_AfterTierUpgrade()
    {
        var store = new InMemorySlidingWindowRateLimitStore();
        var tierCache = new Mock<ISubscriptionTierCache>();
        tierCache.Setup(c => c.GetTierAsync(77L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SubscriptionTiers.Premium);

        var options = Microsoft.Extensions.Options.Options.Create(new RateLimitingOptions
        {
            AnonymousPerHour = 50,
            FreePerHour = 500,
            PremiumPerHour = 2000,
            WindowSeconds = 3600
        });

        var middleware = new SlidingWindowRateLimitMiddleware(
            _ => Task.CompletedTask,
            store,
            tierCache.Object,
            options);

        var ctx = new DefaultHttpContext();
        ctx.Request.Path = "/api/v1/nutrition/recommendations";
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "77"),
            new Claim("subscription_tier", "Free") // stale JWT claim overridden by cache
        ], "Bearer"));

        await middleware.InvokeAsync(ctx);

        ctx.Response.Headers["X-RateLimit-Tier"].ToString().Should().Be("Premium");
        ctx.Response.Headers["X-RateLimit-Limit"].ToString().Should().Be("2000");
    }

    [Fact]
    public async Task TrustedIdentityHeadersMiddleware_ShouldStripSpoofedHeaders_AndMintTrustedOnes()
    {
        var tierCache = new Mock<ISubscriptionTierCache>();
        tierCache.Setup(c => c.GetTierAsync(5L, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SubscriptionTiers.Premium);

        var middleware = new TrustedIdentityHeadersMiddleware(_ => Task.CompletedTask, tierCache.Object);
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers[ServiceHeaders.UserId] = "999";
        ctx.Request.Headers[ServiceHeaders.UserRole] = "Admin";
        ctx.Request.Headers[ServiceHeaders.SubscriptionTier] = "Premium";
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "5"),
            new Claim(ClaimTypes.Role, "Member")
        ], "Bearer"));

        await middleware.InvokeAsync(ctx);

        ctx.Request.Headers[ServiceHeaders.UserId].ToString().Should().Be("5");
        ctx.Request.Headers[ServiceHeaders.UserRole].ToString().Should().Be("Member");
        ctx.Request.Headers[ServiceHeaders.SubscriptionTier].ToString().Should().Be("Premium");
    }

    [Fact]
    public async Task TrustedIdentityHeadersMiddleware_ShouldStripHeadersForAnonymousRequests()
    {
        var tierCache = new Mock<ISubscriptionTierCache>();
        var middleware = new TrustedIdentityHeadersMiddleware(_ => Task.CompletedTask, tierCache.Object);
        var ctx = new DefaultHttpContext();
        ctx.Connection.RemoteIpAddress = IPAddress.Loopback;
        ctx.Request.Headers[ServiceHeaders.UserId] = "123";
        ctx.Request.Headers[ServiceHeaders.UserRole] = "Admin";

        await middleware.InvokeAsync(ctx);

        ctx.Request.Headers.ContainsKey(ServiceHeaders.UserId).Should().BeFalse();
        ctx.Request.Headers.ContainsKey(ServiceHeaders.UserRole).Should().BeFalse();
    }

    [Fact]
    public async Task SubscriptionUpgradedConsumer_ShouldUpdateTierCache()
    {
        var tierCache = new Mock<ISubscriptionTierCache>();
        var consumer = new SubscriptionUpgradedGatewayConsumer(
            tierCache.Object,
            NullLogger<SubscriptionUpgradedGatewayConsumer>.Instance);

        var evt = SubscriptionUpgradedEvent.Create(42L, "premium", DateTime.UtcNow, null);
        var context = Mock.Of<ConsumeContext<SubscriptionUpgradedEvent>>(c => c.Message == evt);

        await consumer.Consume(context);

        tierCache.Verify(
            c => c.SetTierAsync(42L, SubscriptionTiers.Premium, null, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SubscriptionCancelledConsumer_ShouldDowngradeTierCacheToFree()
    {
        var tierCache = new Mock<ISubscriptionTierCache>();
        var consumer = new SubscriptionCancelledGatewayConsumer(
            tierCache.Object,
            NullLogger<SubscriptionCancelledGatewayConsumer>.Instance);

        var evt = SubscriptionCancelledEvent.Create(42L, SubscriptionTiers.Premium, DateTime.UtcNow, "cancelled");
        var context = Mock.Of<ConsumeContext<SubscriptionCancelledEvent>>(c => c.Message == evt);

        await consumer.Consume(context);

        tierCache.Verify(
            c => c.SetTierAsync(42L, SubscriptionTiers.Free, null, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
