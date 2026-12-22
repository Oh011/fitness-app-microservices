namespace Shared.Events;

public sealed record ProfileCompletedEvent(
    long UserId,
    string DisplayName,
    string? Gender,
    DateOnly? DateOfBirth,
    double? HeightCm,
    double? WeightKg,
    Guid EventId,
    DateTime OccurredAtUtc,
    string? CorrelationId = null) : IIntegrationEvent
{
    public static ProfileCompletedEvent Create(
        long userId,
        string displayName,
        string? gender,
        DateOnly? dateOfBirth,
        double? heightCm,
        double? weightKg,
        string? correlationId = null)
        => new(userId, displayName, gender, dateOfBirth, heightCm, weightKg, Guid.NewGuid(), DateTime.UtcNow, correlationId);
}
