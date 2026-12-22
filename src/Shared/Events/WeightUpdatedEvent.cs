namespace Shared.Events;

public sealed record WeightUpdatedEvent(
    long UserId,
    double WeightKg,
    double? PreviousWeightKg,
    DateTime RecordedAtUtc,
    Guid EventId,
    DateTime OccurredAtUtc,
    string? CorrelationId = null) : IIntegrationEvent
{
    public static WeightUpdatedEvent Create(
        long userId,
        double weightKg,
        double? previousWeightKg,
        DateTime recordedAtUtc,
        string? correlationId = null)
        => new(userId, weightKg, previousWeightKg, recordedAtUtc, Guid.NewGuid(), DateTime.UtcNow, correlationId);
}
