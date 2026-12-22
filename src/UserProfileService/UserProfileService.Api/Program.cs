using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Shared.Infrastructure.HealthChecks;
using Shared.Infrastructure.Observability;
using UserProfileService.Infrastructure.DependencyInjection;
using UserProfileService.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddFitnessSerilog("UserProfileService");

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddUserProfileInfrastructure(builder.Configuration);

var jwtSection = builder.Configuration.GetSection("JwtOptions");
var secretKey = jwtSection["SecretKey"] ?? string.Empty;
var issuer = jwtSection["Issuer"] ?? string.Empty;
var audience = jwtSection["Audience"] ?? jwtSection["Audiance"] ?? string.Empty;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = !string.IsNullOrWhiteSpace(issuer),
            ValidIssuer = issuer,
            ValidateAudience = !string.IsNullOrWhiteSpace(audience),
            ValidAudience = audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = !string.IsNullOrWhiteSpace(secretKey),
            IssuerSigningKey = string.IsNullOrWhiteSpace(secretKey)
                ? null
                : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddFitnessHealthChecks()
    .AddDbContextCheck<UserProfileDbContext>("sql-server", tags: [HealthCheckExtensions.ReadyTag])
    .AddRedisReadinessCheck();

var app = builder.Build();

app.UseFitnessObservability();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapFitnessHealthChecks();
app.MapControllers();

app.Run();
