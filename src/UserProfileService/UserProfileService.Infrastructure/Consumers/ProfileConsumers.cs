using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shared.Abstractions;
using Shared.Constants;
using Shared.Events;
using UserProfileService.Application.Abstractions;
using UserProfileService.Domain.Entities;
using UserProfileService.Infrastructure.Persistence;

namespace UserProfileService.Infrastructure.Consumers;

public sealed class UserRegisteredProfileConsumer : IConsumer<UserRegisteredEvent>
{
    private const string ConsumerName = nameof(UserRegisteredProfileConsumer);
    private readonly UserProfileDbContext _dbContext;
    private readonly IEventIdempotencyStore _idempotencyStore;
    private readonly ILogger<UserRegisteredProfileConsumer> _logger;

    public UserRegisteredProfileConsumer(
        UserProfileDbContext dbContext,
        IEventIdempotencyStore idempotencyStore,
        ILogger<UserRegisteredProfileConsumer> logger)
    {
        _dbContext = dbContext;
        _idempotencyStore = idempotencyStore;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<UserRegisteredEvent> context)
    {
        var evt = context.Message;
        if (await _idempotencyStore.HasProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken))
        {
            _logger.LogInformation("Skipping duplicate UserRegisteredEvent {EventId}", evt.EventId);
            return;
        }

        var exists = await _dbContext.UserProfiles.AnyAsync(x => x.UserId == evt.UserId, context.CancellationToken);
        if (!exists)
        {
            _dbContext.UserProfiles.Add(new UserProfile
            {
                UserId = evt.UserId,
                Email = evt.Email,
                DisplayName = evt.UserName,
                SubscriptionTierCached = SubscriptionTiers.Free,
                IsPremiumCached = false,
                Settings = new UserSettings { UserId = evt.UserId }
            });
        }

        await _idempotencyStore.MarkProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken);
        await _dbContext.SaveChangesAsync(context.CancellationToken);

        _logger.LogInformation("Provisioned profile for user {UserId} (event {EventId})", evt.UserId, evt.EventId);
    }
}

public sealed class SubscriptionUpgradedProfileConsumer : IConsumer<SubscriptionUpgradedEvent>
{
    private const string ConsumerName = nameof(SubscriptionUpgradedProfileConsumer);
    private readonly UserProfileDbContext _dbContext;
    private readonly IEventIdempotencyStore _idempotencyStore;
    private readonly IUserProfileCache _cache;
    private readonly ILogger<SubscriptionUpgradedProfileConsumer> _logger;

    public SubscriptionUpgradedProfileConsumer(
        UserProfileDbContext dbContext,
        IEventIdempotencyStore idempotencyStore,
        IUserProfileCache cache,
        ILogger<SubscriptionUpgradedProfileConsumer> logger)
    {
        _dbContext = dbContext;
        _idempotencyStore = idempotencyStore;
        _cache = cache;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SubscriptionUpgradedEvent> context)
    {
        var evt = context.Message;
        if (await _idempotencyStore.HasProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken))
            return;

        var profile = await _dbContext.UserProfiles
            .FirstOrDefaultAsync(x => x.UserId == evt.UserId, context.CancellationToken);

        if (profile is not null)
        {
            var normalized = SubscriptionTiers.Normalize(evt.Tier);
            profile.SubscriptionTierCached = normalized;
            profile.IsPremiumCached = string.Equals(normalized, SubscriptionTiers.Premium, StringComparison.OrdinalIgnoreCase);
            profile.UpdatedAtUtc = DateTime.UtcNow;
        }

        await _idempotencyStore.MarkProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken);
        await _dbContext.SaveChangesAsync(context.CancellationToken);
        await _cache.InvalidateAsync(evt.UserId, context.CancellationToken);

        _logger.LogInformation("Synced premium status for user {UserId} to {Tier}", evt.UserId, evt.Tier);
    }
}

public sealed class SubscriptionCancelledProfileConsumer : IConsumer<SubscriptionCancelledEvent>
{
    private const string ConsumerName = nameof(SubscriptionCancelledProfileConsumer);
    private readonly UserProfileDbContext _dbContext;
    private readonly IEventIdempotencyStore _idempotencyStore;
    private readonly IUserProfileCache _cache;
    private readonly ILogger<SubscriptionCancelledProfileConsumer> _logger;

    public SubscriptionCancelledProfileConsumer(
        UserProfileDbContext dbContext,
        IEventIdempotencyStore idempotencyStore,
        IUserProfileCache cache,
        ILogger<SubscriptionCancelledProfileConsumer> logger)
    {
        _dbContext = dbContext;
        _idempotencyStore = idempotencyStore;
        _cache = cache;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<SubscriptionCancelledEvent> context)
    {
        var evt = context.Message;
        if (await _idempotencyStore.HasProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken))
            return;

        var profile = await _dbContext.UserProfiles
            .FirstOrDefaultAsync(x => x.UserId == evt.UserId, context.CancellationToken);

        if (profile is not null)
        {
            profile.SubscriptionTierCached = SubscriptionTiers.Free;
            profile.IsPremiumCached = false;
            profile.UpdatedAtUtc = DateTime.UtcNow;
        }

        await _idempotencyStore.MarkProcessedAsync(evt.EventId, ConsumerName, context.CancellationToken);
        await _dbContext.SaveChangesAsync(context.CancellationToken);
        await _cache.InvalidateAsync(evt.UserId, context.CancellationToken);

        _logger.LogInformation("Reverted cached subscription status to Free for user {UserId}", evt.UserId);
    }
}
