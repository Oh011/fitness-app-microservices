using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;
using Shared.Infrastructure.Observability;

namespace Shared.Infrastructure.Resilience;

public static class HttpResilienceExtensions
{
    /// <summary>
    /// Attaches correlation ID propagation, exponential retry, and a circuit breaker
    /// to typed inter-service HTTP clients (e.g., Nutrition -> FCE).
    /// </summary>
    public static IHttpClientBuilder AddFitnessResilience(
        this IHttpClientBuilder builder,
        int retryCount = 3,
        int circuitBreakerFailures = 5,
        int breakDurationSeconds = 30)
    {
        builder.Services.AddTransient<CorrelationIdDelegatingHandler>();

        return builder
            .AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
            .AddPolicyHandler(GetRetryPolicy(retryCount))
            .AddPolicyHandler(GetCircuitBreakerPolicy(circuitBreakerFailures, breakDurationSeconds));
    }

    public static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(int retryCount = 3)
        => HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(
                retryCount,
                attempt => TimeSpan.FromMilliseconds(200 * Math.Pow(2, attempt)));

    public static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy(
        int failuresBeforeBreaking = 5,
        int breakDurationSeconds = 30)
        => HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(
                failuresBeforeBreaking,
                TimeSpan.FromSeconds(breakDurationSeconds));
}
