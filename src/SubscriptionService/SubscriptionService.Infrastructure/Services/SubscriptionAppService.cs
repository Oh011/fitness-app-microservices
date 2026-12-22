using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shared.Constants;
using Shared.Events;
using Shared.Infrastructure.Messaging;
using Shared.Results;
using SubscriptionService.Application.Dtos;
using SubscriptionService.Domain.Entities;
using SubscriptionService.Infrastructure.Persistence;

namespace SubscriptionService.Infrastructure.Services;

public sealed class SubscriptionAppService : ISubscriptionService
{
    private readonly SubscriptionDbContext _dbContext;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<SubscriptionAppService> _logger;

    public SubscriptionAppService(
        SubscriptionDbContext dbContext,
        IPublishEndpoint publishEndpoint,
        ILogger<SubscriptionAppService> logger)
    {
        _dbContext = dbContext;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task<Result<SubscriptionStatusDto>> GetStatusAsync(long userId, CancellationToken ct = default)
    {
        var sub = await _dbContext.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, ct);

        if (sub is null)
        {
            return Result<SubscriptionStatusDto>.Success(
                new SubscriptionStatusDto(userId, SubscriptionTiers.Free, SubscriptionStatus.Active.ToString(), false, DateTime.UtcNow, null, null));
        }

        return Result<SubscriptionStatusDto>.Success(Map(sub));
    }

    public async Task<Result<SubscriptionStatusDto>> UpgradeAsync(
        long userId,
        UpgradeSubscriptionRequest request,
        CancellationToken ct = default)
    {
        if (request.DurationDays is <= 0 or > 3650)
            return Result<SubscriptionStatusDto>.Validation("DurationDays must be between 1 and 3650.");

        var now = DateTime.UtcNow;
        var sub = await _dbContext.Subscriptions.FirstOrDefaultAsync(x => x.UserId == userId, ct);
        if (sub is null)
        {
            sub = new UserSubscription { UserId = userId, Tier = SubscriptionTiers.Free, Status = SubscriptionStatus.Active, StartedAtUtc = now };
            _dbContext.Subscriptions.Add(sub);
        }

        var previousTier = sub.Tier;
        var expiresAt = now.AddDays(request.DurationDays);

        if (!sub.TryUpgrade(expiresAt, now))
            return Result<SubscriptionStatusDto>.Success(Map(sub), "User already has an active Premium subscription.");

        _dbContext.SubscriptionHistories.Add(new SubscriptionHistory
        {
            UserId = userId,
            FromTier = previousTier,
            ToTier = SubscriptionTiers.Premium,
            Action = "Upgrade",
            Reason = request.PaymentReference,
            OccurredAtUtc = now
        });

        await _publishEndpoint.Publish(
            SubscriptionUpgradedEvent.Create(userId, SubscriptionTiers.Premium, now, expiresAt, CorrelationContext.Current),
            ct);

        await _dbContext.SaveChangesAsync(ct);
        _logger.LogInformation("Upgraded user {UserId} to Premium until {ExpiresAtUtc}", userId, expiresAt);

        return Result<SubscriptionStatusDto>.Success(Map(sub), "Subscription upgraded to Premium.");
    }

    public async Task<Result<SubscriptionStatusDto>> CancelAsync(
        long userId,
        CancelSubscriptionRequest request,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var sub = await _dbContext.Subscriptions.FirstOrDefaultAsync(x => x.UserId == userId, ct);
        if (sub is null)
            return Result<SubscriptionStatusDto>.NotFound("No active subscription found.");

        var previousTier = sub.Tier;
        if (!sub.TryCancel(now))
            return Result<SubscriptionStatusDto>.Conflict("Subscription is already on the Free tier.");

        _dbContext.SubscriptionHistories.Add(new SubscriptionHistory
        {
            UserId = userId,
            FromTier = previousTier,
            ToTier = SubscriptionTiers.Free,
            Action = "Cancel",
            Reason = request.Reason?.Trim(),
            OccurredAtUtc = now
        });

        await _publishEndpoint.Publish(
            SubscriptionCancelledEvent.Create(userId, previousTier, now, request.Reason?.Trim(), CorrelationContext.Current),
            ct);

        await _dbContext.SaveChangesAsync(ct);
        _logger.LogInformation("Cancelled Premium subscription for user {UserId}", userId);

        return Result<SubscriptionStatusDto>.Success(Map(sub), "Subscription cancelled and reverted to Free tier.");
    }

    private static SubscriptionStatusDto Map(UserSubscription s) => new(
        s.UserId, s.Tier, s.Status.ToString(), s.IsPremium, s.StartedAtUtc, s.ExpiresAtUtc, s.CancelledAtUtc);
}
