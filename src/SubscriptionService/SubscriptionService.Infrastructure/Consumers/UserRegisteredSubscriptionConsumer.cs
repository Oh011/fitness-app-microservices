using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shared.Abstractions;
using Shared.Constants;
using Shared.Events;
using SubscriptionService.Domain.Entities;
using SubscriptionService.Infrastructure.Persistence;

namespace SubscriptionService.Infrastructure.Consumers;

public sealed class UserRegisteredSubscriptionConsumer : IConsumer<UserRegisteredEvent>
{
    private const string ConsumerName = nameof(UserRegisteredSubscriptionConsumer);
    private readonly SubscriptionDbContext _dbContext;
    private readonly IEventIdempotencyStore _idempotencyStore;
    private readonly ILogger<UserRegisteredSubscriptionConsumer> _logger;

    public UserRegisteredSubscriptionConsumer(
        SubscriptionDbContext dbContext,
        IEventIdempotencyStore idempotencyStore,
        ILogger<UserRegisteredSubscriptionConsumer> logger)
    {
        _dbContext = dbContext;
        _idempotencyStore = idempotencyStore;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<UserRegisteredEvent> context)
    {
        var evt = context.Message;
        if (await _idempotencyStore.HasProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken))
            return;

        if (!await _dbContext.Subscriptions.AnyAsync(x => x.UserId == evt.UserId, context.CancellationToken))
        {
            _dbContext.Subscriptions.Add(new UserSubscription
            {
                UserId = evt.UserId,
                Tier = SubscriptionTiers.Free,
                Status = SubscriptionStatus.Active,
                StartedAtUtc = DateTime.UtcNow
            });
        }

        await _idempotencyStore.MarkProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken);
        await _dbContext.SaveChangesAsync(context.CancellationToken);
        _logger.LogInformation("Provisioned Free subscription for user {UserId}", evt.UserId);
    }
}
