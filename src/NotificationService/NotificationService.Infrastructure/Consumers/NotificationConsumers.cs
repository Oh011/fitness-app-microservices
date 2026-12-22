using MassTransit;
using Microsoft.Extensions.Logging;
using NotificationService.Domain.Entities;
using NotificationService.Infrastructure.Persistence;
using Shared.Abstractions;
using Shared.Events;

namespace NotificationService.Infrastructure.Consumers;

public sealed class AchievementEarnedNotificationConsumer : IConsumer<AchievementEarnedEvent>
{
    private const string ConsumerName = nameof(AchievementEarnedNotificationConsumer);
    private readonly NotificationDbContext _dbContext;
    private readonly IEventIdempotencyStore _idempotencyStore;
    private readonly ILogger<AchievementEarnedNotificationConsumer> _logger;

    public AchievementEarnedNotificationConsumer(
        NotificationDbContext dbContext,
        IEventIdempotencyStore idempotencyStore,
        ILogger<AchievementEarnedNotificationConsumer> logger)
    {
        _dbContext = dbContext;
        _idempotencyStore = idempotencyStore;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<AchievementEarnedEvent> context)
    {
        var evt = context.Message;
        if (await _idempotencyStore.HasProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken))
            return;

        _dbContext.Notifications.Add(new Notification
        {
            UserId = evt.UserId,
            Type = NotificationType.Achievement,
            Title = $"Achievement Unlocked: {evt.Title}",
            Message = evt.Description,
            ReferenceCode = evt.AchievementCode
        });

        await _idempotencyStore.MarkProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken);
        await _dbContext.SaveChangesAsync(context.CancellationToken);
        _logger.LogInformation("Created achievement notification {Code} for user {UserId}", evt.AchievementCode, evt.UserId);
    }
}

public sealed class SubscriptionUpgradedNotificationConsumer : IConsumer<SubscriptionUpgradedEvent>
{
    private const string ConsumerName = nameof(SubscriptionUpgradedNotificationConsumer);
    private readonly NotificationDbContext _dbContext;
    private readonly IEventIdempotencyStore _idempotencyStore;
    private readonly ILogger<SubscriptionUpgradedNotificationConsumer> _logger;

    public SubscriptionUpgradedNotificationConsumer(
        NotificationDbContext dbContext,
        IEventIdempotencyStore idempotencyStore,
        ILogger<SubscriptionUpgradedNotificationConsumer> logger)
    {
        _dbContext = dbContext;
        _idempotencyStore = idempotencyStore;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SubscriptionUpgradedEvent> context)
    {
        var evt = context.Message;
        if (await _idempotencyStore.HasProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken))
            return;

        _dbContext.Notifications.Add(new Notification
        {
            UserId = evt.UserId,
            Type = NotificationType.Subscription,
            Title = $"Welcome to {evt.Tier}!",
            Message = $"Your subscription has been upgraded to {evt.Tier}. Enjoy expanded limits and premium features.",
            ReferenceCode = "SUB_UPGRADED"
        });

        await _idempotencyStore.MarkProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken);
        await _dbContext.SaveChangesAsync(context.CancellationToken);
        _logger.LogInformation("Created subscription upgrade notification for user {UserId}", evt.UserId);
    }
}

public sealed class SubscriptionCancelledNotificationConsumer : IConsumer<SubscriptionCancelledEvent>
{
    private const string ConsumerName = nameof(SubscriptionCancelledNotificationConsumer);
    private readonly NotificationDbContext _dbContext;
    private readonly IEventIdempotencyStore _idempotencyStore;
    private readonly ILogger<SubscriptionCancelledNotificationConsumer> _logger;

    public SubscriptionCancelledNotificationConsumer(
        NotificationDbContext dbContext,
        IEventIdempotencyStore idempotencyStore,
        ILogger<SubscriptionCancelledNotificationConsumer> logger)
    {
        _dbContext = dbContext;
        _idempotencyStore = idempotencyStore;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SubscriptionCancelledEvent> context)
    {
        var evt = context.Message;
        if (await _idempotencyStore.HasProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken))
            return;

        _dbContext.Notifications.Add(new Notification
        {
            UserId = evt.UserId,
            Type = NotificationType.Subscription,
            Title = "Subscription Cancelled",
            Message = $"Your {evt.PreviousTier} subscription has been cancelled. Your account is now on the Free tier.",
            ReferenceCode = "SUB_CANCELLED"
        });

        await _idempotencyStore.MarkProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken);
        await _dbContext.SaveChangesAsync(context.CancellationToken);
        _logger.LogInformation("Created subscription cancellation notification for user {UserId}", evt.UserId);
    }
}
