using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;
using Shared.Constants;

namespace Shared.Infrastructure.Observability;

public static class SerilogExtensions
{
    /// <summary>
    /// Configures structured Serilog logging across all microservices and the gateway.
    /// Intentionally excludes request/response bodies and auth headers to prevent secret leakage.
    /// </summary>
    public static WebApplicationBuilder AddFitnessSerilog(
        this WebApplicationBuilder builder,
        string serviceName)
    {
        builder.Host.UseSerilog((context, services, configuration) =>
        {
            configuration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
                .MinimumLevel.Override("MassTransit", LogEventLevel.Information)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Service", serviceName)
                .Enrich.WithProperty("Environment", context.HostingEnvironment.EnvironmentName)
                .WriteTo.Console(outputTemplate:
                    "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] [cid:{CorrelationId}] {Message:lj}{NewLine}{Exception}");
        });

        return builder;
    }

    /// <summary>
    /// Adds correlation ID tracking and concise HTTP request logging (suppressing noisy health checks).
    /// </summary>
    public static WebApplication UseFitnessObservability(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseSerilogRequestLogging(options =>
        {
            options.GetLevel = (httpContext, _, ex) =>
            {
                if (ex != null || httpContext.Response.StatusCode >= 500)
                    return LogEventLevel.Error;

                if (httpContext.Request.Path.StartsWithSegments("/health"))
                    return LogEventLevel.Verbose;

                return httpContext.Response.StatusCode >= 400
                    ? LogEventLevel.Warning
                    : LogEventLevel.Information;
            };

            options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            {
                if (httpContext.Items.TryGetValue(CorrelationConstants.HeaderName, out var cid) && cid is string correlationId)
                {
                    diagnosticContext.Set(CorrelationConstants.LogPropertyName, correlationId);
                }

                diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
                diagnosticContext.Set("StatusCode", httpContext.Response.StatusCode);
            };
        });

        return app;
    }
}
