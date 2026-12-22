using MassTransit;
using Serilog.Context;
using Shared.Constants;

namespace Shared.Infrastructure.Messaging;

/// <summary>
/// Propagates <c>X-Correlation-Id</c> from incoming MassTransit message headers into the
/// current Serilog <see cref="LogContext"/> and <see cref="CorrelationContext"/>.
/// </summary>
public sealed class CorrelationIdConsumeFilter<T> : IFilter<ConsumeContext<T>>
    where T : class
{
    public async Task Send(ConsumeContext<T> context, IPipe<ConsumeContext<T>> next)
    {
        var correlationId = context.Headers.Get<string>(CorrelationConstants.HeaderName)
                            ?? context.CorrelationId?.ToString()
                            ?? Guid.NewGuid().ToString("N");

        CorrelationContext.Current = correlationId;
        using (Serilog.Context.LogContext.PushProperty(CorrelationConstants.LogPropertyName, correlationId))
        {
            try
            {
                await next.Send(context);
            }
            finally
            {
                CorrelationContext.Current = null;
            }
        }
    }

    public void Probe(ProbeContext context) => context.CreateFilterScope("correlationIdConsume");
}

/// <summary>
/// Attaches the active <c>X-Correlation-Id</c> to every outgoing published message.
/// </summary>
public sealed class CorrelationIdPublishFilter<T> : IFilter<PublishContext<T>>
    where T : class
{
    public Task Send(PublishContext<T> context, IPipe<PublishContext<T>> next)
    {
        var correlationId = CorrelationContext.Current;
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            context.Headers.Set(CorrelationConstants.HeaderName, correlationId);
        }

        return next.Send(context);
    }

    public void Probe(ProbeContext context) => context.CreateFilterScope("correlationIdPublish");
}

/// <summary>
/// Attaches the active <c>X-Correlation-Id</c> to every outgoing sent command/message.
/// </summary>
public sealed class CorrelationIdSendFilter<T> : IFilter<SendContext<T>>
    where T : class
{
    public Task Send(SendContext<T> context, IPipe<SendContext<T>> next)
    {
        var correlationId = CorrelationContext.Current;
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            context.Headers.Set(CorrelationConstants.HeaderName, correlationId);
        }

        return next.Send(context);
    }

    public void Probe(ProbeContext context) => context.CreateFilterScope("correlationIdSend");
}
