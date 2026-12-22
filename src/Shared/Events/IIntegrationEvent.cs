namespace Shared.Events;

/// <summary>
/// Marker contract for all asynchronous integration events published via RabbitMQ/MassTransit.
/// All events share canonical tracking metadata and use <see cref="long"/> for user identifiers
/// to match <c>AuthenticationService</c>'s <c>ApplicationUser.Id</c>.
/// </summary>
public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTime OccurredAtUtc { get; }
    string? CorrelationId { get; }
}
