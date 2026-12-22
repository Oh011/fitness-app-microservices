using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Abstractions;
using Shared.Infrastructure.Messaging;
using SubscriptionService.Application.Dtos;
using SubscriptionService.Infrastructure.Consumers;
using SubscriptionService.Infrastructure.Persistence;
using SubscriptionService.Infrastructure.Services;

namespace SubscriptionService.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSubscriptionInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
                               ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

        services.AddDbContext<SubscriptionDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IEventIdempotencyStore, EfEventIdempotencyStore<SubscriptionDbContext>>();
        services.AddScoped<ISubscriptionService, SubscriptionAppService>();

        services.AddFitnessMessaging<SubscriptionDbContext>(
            configuration,
            endpointPrefix: "subscription-service",
            bus => bus.AddConsumer<UserRegisteredSubscriptionConsumer>());

        return services;
    }
}
