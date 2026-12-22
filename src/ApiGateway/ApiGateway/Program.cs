using System.Text;
using System.Text.Json;
using ApiGateway.Consumers;
using ApiGateway.Middleware;
using ApiGateway.Options;
using ApiGateway.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Shared.Errors;
using Shared.Infrastructure.HealthChecks;
using Shared.Infrastructure.Messaging;
using Shared.Infrastructure.Observability;
using Shared.Options;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.AddFitnessSerilog("ApiGateway");

// Options
builder.Services.Configure<RateLimitingOptions>(
    builder.Configuration.GetSection(RateLimitingOptions.SectionName));
builder.Services.Configure<RedisOptions>(
    builder.Configuration.GetSection(RedisOptions.SectionName));
builder.Services.Configure<DownstreamServicesOptions>(
    builder.Configuration.GetSection(DownstreamServicesOptions.SectionName));

// Redis & Rate Limiting
var redisOptions = builder.Configuration
    .GetSection(RedisOptions.SectionName)
    .Get<RedisOptions>() ?? new RedisOptions();

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
{
    var config = ConfigurationOptions.Parse(redisOptions.ConnectionString);
    config.AbortOnConnectFail = false;
    config.ConnectRetry = 3;
    return ConnectionMultiplexer.Connect(config);
});

builder.Services.AddSingleton<InMemorySlidingWindowRateLimitStore>();
builder.Services.AddSingleton<IRateLimitStore>(sp =>
{
    var options = sp.GetRequiredService<IOptions<RateLimitingOptions>>().Value;
    return new RedisSlidingWindowRateLimitStore(
        sp.GetRequiredService<IConnectionMultiplexer>(),
        sp.GetRequiredService<ILogger<RedisSlidingWindowRateLimitStore>>(),
        sp.GetRequiredService<InMemorySlidingWindowRateLimitStore>(),
        options.UseInMemoryFallback);
});
builder.Services.AddSingleton<ISubscriptionTierCache, RedisSubscriptionTierCache>();

// JWT Authentication (forwards validated principal & rejects invalid tokens with AUTH_TOKEN_INVALID)
var jwtOptions = builder.Configuration
    .GetSection(GatewayJwtOptions.SectionName)
    .Get<GatewayJwtOptions>() ?? new GatewayJwtOptions();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = !string.IsNullOrWhiteSpace(jwtOptions.Issuer),
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = !string.IsNullOrWhiteSpace(jwtOptions.ResolvedAudience),
            ValidAudience = jwtOptions.ResolvedAudience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = !string.IsNullOrWhiteSpace(jwtOptions.SecretKey),
            IssuerSigningKey = string.IsNullOrWhiteSpace(jwtOptions.SecretKey)
                ? null
                : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                if (context.AuthenticateFailure is null)
                    return;

                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";

                var payload = new
                {
                    success = false,
                    statusCode = StatusCodes.Status401Unauthorized,
                    errorCode = ErrorCodes.AuthTokenInvalid,
                    message = "Authentication token is invalid or expired.",
                    timeStamp = DateTime.UtcNow
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
            }
        };
    });

builder.Services.AddAuthorization();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("GatewayCors", policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
        if (origins is { Length: > 0 })
            policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
        else
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

// MassTransit (stateless edge consumers to sync subscription tier cache on upgrades/cancellations)
builder.Services.AddFitnessMessagingStateless(
    builder.Configuration,
    endpointPrefix: "api-gateway",
    bus =>
    {
        bus.AddConsumer<SubscriptionUpgradedGatewayConsumer>();
        bus.AddConsumer<SubscriptionCancelledGatewayConsumer>();
    });

// YARP Reverse Proxy
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// Health Checks (self + Redis + MassTransit auto-registered ready check)
builder.Services.AddFitnessHealthChecks()
    .AddRedisReadinessCheck();

// HttpClient for aggregated downstream health checks
builder.Services.AddHttpClient("DownstreamHealth", client =>
{
    client.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();

app.UseCors("GatewayCors");
app.UseFitnessObservability();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<SlidingWindowRateLimitMiddleware>();
app.UseMiddleware<TrustedIdentityHeadersMiddleware>();

app.MapFitnessHealthChecks();

// Aggregated health snapshot across the 8 active downstream microservices
app.MapGet("/health/services", async (
    IHttpClientFactory httpClientFactory,
    IOptions<DownstreamServicesOptions> downstreamOptions,
    CancellationToken ct) =>
{
    var client = httpClientFactory.CreateClient("DownstreamHealth");
    var results = new Dictionary<string, object>();
    var allHealthy = true;

    foreach (var (serviceName, url) in downstreamOptions.Value.Endpoints)
    {
        try
        {
            using var response = await client.GetAsync(url, ct);
            var isHealthy = response.IsSuccessStatusCode;
            if (!isHealthy) allHealthy = false;
            results[serviceName] = new { status = isHealthy ? "Healthy" : "Unhealthy", statusCode = (int)response.StatusCode };
        }
        catch (Exception ex)
        {
            allHealthy = false;
            results[serviceName] = new { status = "Unhealthy", error = ex.Message };
        }
    }

    return Results.Json(
        new { status = allHealthy ? HealthStatus.Healthy.ToString() : HealthStatus.Degraded.ToString(), services = results },
        statusCode: allHealthy ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
});

app.MapReverseProxy();

app.Run();
