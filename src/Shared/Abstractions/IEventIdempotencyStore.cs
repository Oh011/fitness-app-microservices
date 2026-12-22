namespace Shared.Abstractions;

/// <summary>
/// Tracks processed integration event IDs per consumer to guarantee idempotent handling.
/// </summary>
public interface IEventIdempotencyStore
{
    Task<bool> HasProcessedAsync(Guid eventId, string consumerName, CancellationToken cancellationToken = default);
    Task MarkProcessedAsync(Guid eventId, string consumerName, CancellationToken cancellationToken = default);
}
