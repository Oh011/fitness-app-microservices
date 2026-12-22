using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NotificationService.Application.Dtos;
using NotificationService.Infrastructure.Consumers;
using NotificationService.Infrastructure.Persistence;
using NotificationService.Infrastructure.Services;
using Shared.Abstractions;
using Shared.Infrastructure.Messaging;

namespace NotificationService.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddNotificationInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
                               ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

        services.AddDbContext<NotificationDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IEventIdempotencyStore, EfEventIdempotencyStore<NotificationDbContext>>();
        services.AddScoped<INotificationService, NotificationAppService>();

        services.AddFitnessMessaging<NotificationDbContext>(
            configuration,
            endpointPrefix: "notification-service",
            bus =>
            {
                bus.AddConsumer<AchievementEarnedNotificationConsumer>();
                bus.AddConsumer<SubscriptionUpgradedNotificationConsumer>();
                bus.AddConsumer<SubscriptionCancelledNotificationConsumer>();
            });

        return services;
    }
}
