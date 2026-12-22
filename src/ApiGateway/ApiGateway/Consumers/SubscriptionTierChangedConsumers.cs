using ApiGateway.RateLimiting;
using MassTransit;
using Shared.Constants;
using Shared.Events;

namespace ApiGateway.Consumers;

public sealed class SubscriptionUpgradedGatewayConsumer : IConsumer<SubscriptionUpgradedEvent>
{
    private readonly ISubscriptionTierCache _tierCache;
    private readonly ILogger<SubscriptionUpgradedGatewayConsumer> _logger;

    public SubscriptionUpgradedGatewayConsumer(
        ISubscriptionTierCache tierCache,
        ILogger<SubscriptionUpgradedGatewayConsumer> logger)
    {
        _tierCache = tierCache;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SubscriptionUpgradedEvent> context)
    {
        var evt = context.Message;
        var normalizedTier = SubscriptionTiers.Normalize(evt.Tier);
        await _tierCache.SetTierAsync(evt.UserId, normalizedTier, cancellationToken: context.CancellationToken);

        _logger.LogInformation(
            "Updated gateway rate-limit tier cache for user {UserId} to {Tier} (event {EventId})",
            evt.UserId,
            normalizedTier,
            evt.EventId);
    }
}

public sealed class SubscriptionCancelledGatewayConsumer : IConsumer<SubscriptionCancelledEvent>
{
    private readonly ISubscriptionTierCache _tierCache;
    private readonly ILogger<SubscriptionCancelledGatewayConsumer> _logger;

    public SubscriptionCancelledGatewayConsumer(
        ISubscriptionTierCache tierCache,
        ILogger<SubscriptionCancelledGatewayConsumer> logger)
    {
        _tierCache = tierCache;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SubscriptionCancelledEvent> context)
    {
        var evt = context.Message;
        await _tierCache.SetTierAsync(evt.UserId, SubscriptionTiers.Free, cancellationToken: context.CancellationToken);

        _logger.LogInformation(
            "Downgraded gateway rate-limit tier cache for user {UserId} to Free (event {EventId})",
            evt.UserId,
            evt.EventId);
    }
}
