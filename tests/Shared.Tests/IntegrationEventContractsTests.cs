using System.Text.Json;
using FluentAssertions;
using Shared.Constants;
using Shared.Events;
using Xunit;

namespace Shared.Tests;

public class IntegrationEventContractsTests
{
    [Fact]
    public void UserRegisteredEvent_ShouldUseCanonicalLongUserId_AndRoundTripJson()
    {
        var evt = UserRegisteredEvent.Create(42L, "alice@example.com", "alice", "cid-123");

        var json = JsonSerializer.Serialize(evt);
        var deserialized = JsonSerializer.Deserialize<UserRegisteredEvent>(json);

        deserialized.Should().NotBeNull();
        deserialized!.UserId.Should().Be(42L);
        deserialized.Email.Should().Be("alice@example.com");
        deserialized.UserName.Should().Be("alice");
        deserialized.EventId.Should().Be(evt.EventId).And.NotBeEmpty();
        deserialized.CorrelationId.Should().Be("cid-123");
    }

    [Fact]
    public void AllSixCoreEvents_ShouldImplementIIntegrationEvent_WithLongUserId()
    {
        IIntegrationEvent[] events =
        [
            UserRegisteredEvent.Create(1L, "a@b.com", "user1"),
            ProfileCompletedEvent.Create(1L, "Alice", "Female", new DateOnly(1995, 5, 1), 170, 62),
            WeightUpdatedEvent.Create(1L, 61.5, 62.0, DateTime.UtcNow),
            SubscriptionUpgradedEvent.Create(1L, SubscriptionTiers.Premium, DateTime.UtcNow, null),
            SubscriptionCancelledEvent.Create(1L, SubscriptionTiers.Premium, DateTime.UtcNow, "user_request"),
            AchievementEarnedEvent.Create(1L, "STREAK_7", "7-Day Streak", "Completed workouts 7 days in a row")
        ];

        events.Should().HaveCount(6);
        events.Select(e => e.EventId).Should().OnlyHaveUniqueItems();
        events.Should().AllSatisfy(e => e.OccurredAtUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5)));
    }

    [Theory]
    [InlineData("free", "Free", true)]
    [InlineData("PREMIUM", "Premium", true)]
    [InlineData("enterprise", "Free", false)]
    [InlineData(null, "Free", false)]
    public void SubscriptionTiers_ValidationAndNormalization_ShouldWork(string? input, string expectedNormalized, bool expectedValid)
    {
        SubscriptionTiers.IsValid(input).Should().Be(expectedValid);
        SubscriptionTiers.Normalize(input).Should().Be(expectedNormalized);
    }

    [Fact]
    public void CacheKeys_ShouldFormatConsistently()
    {
        CacheKeys.RateLimitAnonymous("1.2.3.4").Should().Be("rl:anon:1.2.3.4");
        CacheKeys.RateLimitUser(99L, "Premium").Should().Be("rl:user:premium:99");
        CacheKeys.UserSubscriptionTier(99L).Should().Be("sub:tier:99");
        CacheKeys.OtpResendCooldown(" Alice@Example.com ").Should().Be("auth:otp:cooldown:alice@example.com");
    }
}
