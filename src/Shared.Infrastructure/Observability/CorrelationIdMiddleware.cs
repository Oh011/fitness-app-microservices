using Microsoft.AspNetCore.Http;
using Serilog.Context;
using Shared.Constants;
using Shared.Infrastructure.Messaging;

namespace Shared.Infrastructure.Observability;

/// <summary>
/// Reads <c>X-Correlation-Id</c> from incoming requests (or generates one when missing),
/// echoes it on the response, stores it in <see cref="CorrelationContext"/>, and pushes
/// it into Serilog <see cref="LogContext"/>.
/// </summary>
public sealed class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(CorrelationConstants.HeaderName, out var headerValues)
                            && !string.IsNullOrWhiteSpace(headerValues.FirstOrDefault())
            ? headerValues.First()!
            : Guid.NewGuid().ToString("N");

        context.Items[CorrelationConstants.HeaderName] = correlationId;
        context.Response.Headers[CorrelationConstants.HeaderName] = correlationId;
        CorrelationContext.Current = correlationId;

        using (LogContext.PushProperty(CorrelationConstants.LogPropertyName, correlationId))
        {
            try
            {
                await _next(context);
            }
            finally
            {
                CorrelationContext.Current = null;
            }
        }
    }
}
