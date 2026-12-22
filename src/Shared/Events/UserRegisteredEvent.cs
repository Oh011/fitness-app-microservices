namespace Shared.Events;

public sealed record UserRegisteredEvent(
    long UserId,
    string Email,
    string UserName,
    Guid EventId,
    DateTime OccurredAtUtc,
    string? CorrelationId = null) : IIntegrationEvent
{
    public static UserRegisteredEvent Create(long userId, string email, string userName, string? correlationId = null)
        => new(userId, email, userName, Guid.NewGuid(), DateTime.UtcNow, correlationId);
}
