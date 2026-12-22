using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProgressTrackingService.Application.Abstractions;
using ProgressTrackingService.Infrastructure.Persistence;
using ProgressTrackingService.Infrastructure.Services;
using Shared.Abstractions;
using Shared.Infrastructure.Messaging;

namespace ProgressTrackingService.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddProgressTrackingInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
                               ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

        services.AddDbContext<ProgressTrackingDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IEventIdempotencyStore, EfEventIdempotencyStore<ProgressTrackingDbContext>>();
        services.AddScoped<IProgressTrackingService, ProgressTrackingAppService>();

        services.AddFitnessMessaging<ProgressTrackingDbContext>(
            configuration,
            endpointPrefix: "progress-tracking-service");

        return services;
    }
}
