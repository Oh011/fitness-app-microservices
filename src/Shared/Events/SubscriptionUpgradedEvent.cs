namespace Shared.Events;

public sealed record SubscriptionUpgradedEvent(
    long UserId,
    string Tier,
    DateTime StartedAtUtc,
    DateTime? ExpiresAtUtc,
    Guid EventId,
    DateTime OccurredAtUtc,
    string? CorrelationId = null) : IIntegrationEvent
{
    public static SubscriptionUpgradedEvent Create(
        long userId,
        string tier,
        DateTime startedAtUtc,
        DateTime? expiresAtUtc,
        string? correlationId = null)
        => new(userId, tier, startedAtUtc, expiresAtUtc, Guid.NewGuid(), DateTime.UtcNow, correlationId);
}
