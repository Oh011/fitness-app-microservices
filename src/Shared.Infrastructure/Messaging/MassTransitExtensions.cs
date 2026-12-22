using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Options;

namespace Shared.Infrastructure.Messaging;

public static class MassTransitExtensions
{
    /// <summary>
    /// Configures MassTransit over RabbitMQ with optional EF Core transactional outbox,
    /// exponential retry, and automatic <c>X-Correlation-Id</c> header propagation.
    /// </summary>
    public static IServiceCollection AddFitnessMessaging<TDbContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string endpointPrefix,
        Action<IBusRegistrationConfigurator>? configureConsumers = null)
        where TDbContext : DbContext
    {
        var rabbitOptions = configuration
            .GetSection(RabbitMqOptions.SectionName)
            .Get<RabbitMqOptions>() ?? new RabbitMqOptions();

        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));

        services.AddMassTransit(bus =>
        {
            bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(endpointPrefix, false));

            configureConsumers?.Invoke(bus);

            if (rabbitOptions.UseOutbox)
            {
                bus.AddEntityFrameworkOutbox<TDbContext>(outbox =>
                {
                    outbox.UseSqlServer();
                    outbox.UseBusOutbox();
                    outbox.QueryDelay = TimeSpan.FromSeconds(5);
                });
            }

            bus.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbitOptions.Host, rabbitOptions.Port, rabbitOptions.VirtualHost, h =>
                {
                    h.Username(rabbitOptions.Username);
                    h.Password(rabbitOptions.Password);
                });

                cfg.UseConsumeFilter(typeof(CorrelationIdConsumeFilter<>), context);
                cfg.UsePublishFilter(typeof(CorrelationIdPublishFilter<>), context);
                cfg.UseSendFilter(typeof(CorrelationIdSendFilter<>), context);

                cfg.UseMessageRetry(retry =>
                    retry.Exponential(
                        retryLimit: 3,
                        minInterval: TimeSpan.FromSeconds(1),
                        maxInterval: TimeSpan.FromSeconds(10),
                        intervalDelta: TimeSpan.FromSeconds(2)));

                cfg.ConfigureEndpoints(context);
            });
        });

        return services;
    }

    /// <summary>
    /// Configures MassTransit over RabbitMQ without an EF Core outbox (for edge/stateless
    /// hosts such as <c>ApiGateway</c> that only consume events like <c>SubscriptionUpgradedEvent</c>).
    /// </summary>
    public static IServiceCollection AddFitnessMessagingStateless(
        this IServiceCollection services,
        IConfiguration configuration,
        string endpointPrefix,
        Action<IBusRegistrationConfigurator>? configureConsumers = null)
    {
        var rabbitOptions = configuration
            .GetSection(RabbitMqOptions.SectionName)
            .Get<RabbitMqOptions>() ?? new RabbitMqOptions();

        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));

        services.AddMassTransit(bus =>
        {
            bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(endpointPrefix, false));
            configureConsumers?.Invoke(bus);

            bus.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbitOptions.Host, rabbitOptions.Port, rabbitOptions.VirtualHost, h =>
                {
                    h.Username(rabbitOptions.Username);
                    h.Password(rabbitOptions.Password);
                });

                cfg.UseConsumeFilter(typeof(CorrelationIdConsumeFilter<>), context);
                cfg.UsePublishFilter(typeof(CorrelationIdPublishFilter<>), context);
                cfg.UseSendFilter(typeof(CorrelationIdSendFilter<>), context);

                cfg.UseMessageRetry(retry =>
                    retry.Exponential(
                        retryLimit: 3,
                        minInterval: TimeSpan.FromSeconds(1),
                        maxInterval: TimeSpan.FromSeconds(10),
                        intervalDelta: TimeSpan.FromSeconds(2)));

                cfg.ConfigureEndpoints(context);
            });
        });

        return services;
    }

    /// <summary>
    /// Registers MassTransit's transactional inbox/outbox tables on the supplied <see cref="ModelBuilder"/>.
    /// Call this inside <c>OnModelCreating</c> for every service using the EF Core outbox.
    /// </summary>
    public static void ApplyMassTransitOutboxConfiguration(this ModelBuilder modelBuilder)
    {
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
        modelBuilder.ApplyConfiguration(new ProcessedMessageConfiguration());
    }
}
