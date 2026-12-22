using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Abstractions;
using Shared.Infrastructure.Messaging;
using Shared.Options;
using StackExchange.Redis;
using UserProfileService.Application.Abstractions;
using UserProfileService.Infrastructure.Consumers;
using UserProfileService.Infrastructure.Persistence;
using UserProfileService.Infrastructure.Services;

namespace UserProfileService.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUserProfileInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
                               ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

        services.AddDbContext<UserProfileDbContext>(options =>
            options.UseSqlServer(connectionString));

        var redisOptions = configuration.GetSection(RedisOptions.SectionName).Get<RedisOptions>() ?? new RedisOptions();
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var cfg = ConfigurationOptions.Parse(redisOptions.ConnectionString);
            cfg.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(cfg);
        });

        services.AddScoped<IEventIdempotencyStore, EfEventIdempotencyStore<UserProfileDbContext>>();
        services.AddSingleton<IUserProfileCache, RedisUserProfileCache>();
        services.AddSingleton<IAvatarStorageService, LocalAvatarStorageService>();
        services.AddScoped<IUserProfileService, UserProfileAppService>();

        services.AddFitnessMessaging<UserProfileDbContext>(
            configuration,
            endpointPrefix: "user-profile-service",
            bus =>
            {
                bus.AddConsumer<UserRegisteredProfileConsumer>();
                bus.AddConsumer<SubscriptionUpgradedProfileConsumer>();
                bus.AddConsumer<SubscriptionCancelledProfileConsumer>();
            });

        return services;
    }
}
