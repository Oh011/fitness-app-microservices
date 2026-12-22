namespace Shared.Infrastructure.Messaging;

/// <summary>
/// Persisted record used by consumers to guarantee at-most-once side effects
/// when RabbitMQ delivers an integration event more than once.
/// </summary>
public sealed class ProcessedMessage
{
    public Guid EventId { get; set; }
    public string ConsumerName { get; set; } = string.Empty;
    public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
}
