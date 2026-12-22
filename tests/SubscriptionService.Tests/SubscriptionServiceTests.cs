using FluentAssertions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Shared.Constants;
using Shared.Events;
using Shared.Infrastructure.Messaging;
using SubscriptionService.Application.Dtos;
using SubscriptionService.Infrastructure.Consumers;
using SubscriptionService.Infrastructure.Persistence;
using SubscriptionService.Infrastructure.Services;
using Xunit;

namespace SubscriptionService.Tests;

public class SubscriptionServiceTests
{
    private static SubscriptionDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<SubscriptionDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new SubscriptionDbContext(options);
    }

    [Fact]
    public async Task UpgradeAndCancel_ShouldTransitionTiers_RecordHistory_AndPublishEvents()
    {
        await using var db = CreateDbContext();
        var publisher = new Mock<IPublishEndpoint>();
        var service = new SubscriptionAppService(db, publisher.Object, NullLogger<SubscriptionAppService>.Instance);

        var upgraded = await service.UpgradeAsync(12L, new UpgradeSubscriptionRequest(30, "pay_123"));
        upgraded.IsSuccess.Should().BeTrue();
        upgraded.Value!.Tier.Should().Be(SubscriptionTiers.Premium);
        upgraded.Value.IsPremium.Should().BeTrue();

        // Duplicate upgrade should be idempotent and NOT emit a duplicate event
        var secondUpgrade = await service.UpgradeAsync(12L, new UpgradeSubscriptionRequest(30, "pay_456"));
        secondUpgrade.IsSuccess.Should().BeTrue();

        var cancelled = await service.CancelAsync(12L, new CancelSubscriptionRequest("too_expensive"));
        cancelled.IsSuccess.Should().BeTrue();
        cancelled.Value!.Tier.Should().Be(SubscriptionTiers.Free);
        cancelled.Value.IsPremium.Should().BeFalse();

        // Second cancel returns Conflict
        var secondCancel = await service.CancelAsync(12L, new CancelSubscriptionRequest("duplicate"));
        secondCancel.IsSuccess.Should().BeFalse();

        (await db.SubscriptionHistories.CountAsync(x => x.UserId == 12L)).Should().Be(2);
        publisher.Verify(p => p.Publish(It.Is<SubscriptionUpgradedEvent>(e => e.UserId == 12L && e.Tier == SubscriptionTiers.Premium), It.IsAny<CancellationToken>()), Times.Once);
        publisher.Verify(p => p.Publish(It.Is<SubscriptionCancelledEvent>(e => e.UserId == 12L && e.PreviousTier == SubscriptionTiers.Premium), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UserRegisteredConsumer_ShouldProvisionFreeTierIdempotently()
    {
        await using var db = CreateDbContext();
        var idempotency = new EfEventIdempotencyStore<SubscriptionDbContext>(db);
        var consumer = new UserRegisteredSubscriptionConsumer(
            db, idempotency, NullLogger<UserRegisteredSubscriptionConsumer>.Instance);

        var evt = UserRegisteredEvent.Create(99L, "nina@example.com", "nina");
        var ctx = Mock.Of<ConsumeContext<UserRegisteredEvent>>(c => c.Message == evt);

        await consumer.Consume(ctx);
        await consumer.Consume(ctx);

        var sub = await db.Subscriptions.SingleAsync(x => x.UserId == 99L);
        sub.Tier.Should().Be(SubscriptionTiers.Free);
        (await db.ProcessedMessages.CountAsync(x => x.EventId == evt.EventId)).Should().Be(1);
    }
}
