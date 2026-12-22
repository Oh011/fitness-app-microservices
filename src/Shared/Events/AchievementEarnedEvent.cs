namespace Shared.Events;

public sealed record AchievementEarnedEvent(
    long UserId,
    string AchievementCode,
    string Title,
    string Description,
    Guid EventId,
    DateTime OccurredAtUtc,
    string? CorrelationId = null) : IIntegrationEvent
{
    public static AchievementEarnedEvent Create(
        long userId,
        string achievementCode,
        string title,
        string description,
        string? correlationId = null)
        => new(userId, achievementCode, title, description, Guid.NewGuid(), DateTime.UtcNow, correlationId);
}
