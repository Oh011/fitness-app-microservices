namespace Shared.Infrastructure.Messaging;

/// <summary>
/// Async-local holder for the active request/message correlation ID so HTTP middleware,
/// DelegatingHandlers, and MassTransit filters can share it cleanly.
/// </summary>
public static class CorrelationContext
{
    private static readonly AsyncLocal<string?> CurrentCorrelationId = new();

    public static string? Current
    {
        get => CurrentCorrelationId.Value;
        set => CurrentCorrelationId.Value = value;
    }
}
