using FluentAssertions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NotificationService.Domain.Entities;
using NotificationService.Infrastructure.Consumers;
using NotificationService.Infrastructure.Persistence;
using NotificationService.Infrastructure.Services;
using Shared.Constants;
using Shared.Errors;
using Shared.Events;
using Shared.Infrastructure.Messaging;
using Xunit;

namespace NotificationService.Tests;

public class NotificationServiceTests
{
    private static NotificationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<NotificationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new NotificationDbContext(options);
    }

    [Fact]
    public async Task AchievementEarnedConsumer_ShouldBeIdempotent()
    {
        await using var db = CreateDbContext();
        var idempotency = new EfEventIdempotencyStore<NotificationDbContext>(db);
        var consumer = new AchievementEarnedNotificationConsumer(
            db, idempotency, NullLogger<AchievementEarnedNotificationConsumer>.Instance);

        var evt = AchievementEarnedEvent.Create(15L, "STREAK_7", "7-Day Warrior", "7 days straight!");
        var ctx = Mock.Of<ConsumeContext<AchievementEarnedEvent>>(c => c.Message == evt);

        await consumer.Consume(ctx);
        await consumer.Consume(ctx);

        (await db.Notifications.CountAsync(x => x.UserId == 15L)).Should().Be(1);
        (await db.ProcessedMessages.CountAsync(x => x.EventId == evt.EventId)).Should().Be(1);
    }

    [Fact]
    public async Task SubscriptionConsumers_ShouldCreateNotificationsOncePerEvent()
    {
        await using var db = CreateDbContext();
        var idempotency = new EfEventIdempotencyStore<NotificationDbContext>(db);

        var upgradeConsumer = new SubscriptionUpgradedNotificationConsumer(
            db, idempotency, NullLogger<SubscriptionUpgradedNotificationConsumer>.Instance);
        var cancelConsumer = new SubscriptionCancelledNotificationConsumer(
            db, idempotency, NullLogger<SubscriptionCancelledNotificationConsumer>.Instance);

        await upgradeConsumer.Consume(Mock.Of<ConsumeContext<SubscriptionUpgradedEvent>>(
            c => c.Message == SubscriptionUpgradedEvent.Create(22L, SubscriptionTiers.Premium, DateTime.UtcNow, null)));

        await cancelConsumer.Consume(Mock.Of<ConsumeContext<SubscriptionCancelledEvent>>(
            c => c.Message == SubscriptionCancelledEvent.Create(22L, SubscriptionTiers.Premium, DateTime.UtcNow, "user_request")));

        var list = await db.Notifications.Where(x => x.UserId == 22L).ToListAsync();
        list.Should().HaveCount(2);
        list.Select(x => x.ReferenceCode).Should().BeEquivalentTo(["SUB_UPGRADED", "SUB_CANCELLED"]);
    }

    [Fact]
    public async Task GetNotificationsAndMarkAsRead_ShouldFilterUnreadAndEnforceOwnership()
    {
        await using var db = CreateDbContext();
        var n1 = new Notification { UserId = 3L, Title = "One", Message = "Msg1", IsRead = false };
        var n2 = new Notification { UserId = 3L, Title = "Two", Message = "Msg2", IsRead = true };
        var otherUserNote = new Notification { UserId = 99L, Title = "Other", Message = "Private" };
        db.Notifications.AddRange(n1, n2, otherUserNote);
        await db.SaveChangesAsync();

        var service = new NotificationAppService(db);

        var page = await service.GetNotificationsAsync(3L, unreadOnly: true);
        page.IsSuccess.Should().BeTrue();
        page.Value!.Items.Should().ContainSingle(x => x.Id == n1.Id);
        page.Value.UnreadCount.Should().Be(1);

        var forbidden = await service.MarkAsReadAsync(3L, otherUserNote.Id);
        forbidden.IsSuccess.Should().BeFalse();
        forbidden.Error.Should().Be(ErrorType.Forbidden);

        var marked = await service.MarkAsReadAsync(3L, n1.Id);
        marked.IsSuccess.Should().BeTrue();
        marked.Value!.IsRead.Should().BeTrue();
        marked.Value.ReadAtUtc.Should().NotBeNull();
    }
}
