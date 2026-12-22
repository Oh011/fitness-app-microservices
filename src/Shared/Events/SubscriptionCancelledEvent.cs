namespace Shared.Events;

public sealed record SubscriptionCancelledEvent(
    long UserId,
    string PreviousTier,
    DateTime CancelledAtUtc,
    string? Reason,
    Guid EventId,
    DateTime OccurredAtUtc,
    string? CorrelationId = null) : IIntegrationEvent
{
    public static SubscriptionCancelledEvent Create(
        long userId,
        string previousTier,
        DateTime cancelledAtUtc,
        string? reason = null,
        string? correlationId = null)
        => new(userId, previousTier, cancelledAtUtc, reason, Guid.NewGuid(), DateTime.UtcNow, correlationId);
}
