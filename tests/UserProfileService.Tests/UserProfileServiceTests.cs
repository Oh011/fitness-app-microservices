using FluentAssertions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Shared.Constants;
using Shared.Events;
using Shared.Infrastructure.Messaging;
using UserProfileService.Application.Abstractions;
using UserProfileService.Application.Dtos;
using UserProfileService.Application.Validation;
using UserProfileService.Domain.Entities;
using UserProfileService.Infrastructure.Consumers;
using UserProfileService.Infrastructure.Persistence;
using UserProfileService.Infrastructure.Services;
using Xunit;

namespace UserProfileService.Tests;

public class UserProfileServiceTests
{
    private static UserProfileDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<UserProfileDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new UserProfileDbContext(options);
    }

    [Theory]
    [InlineData("avatar.jpg", "image/jpeg", 1024, true, ".jpg")]
    [InlineData("photo.jpeg", "image/jpeg", 5 * 1024 * 1024, true, ".jpg")]
    [InlineData("pic.png", "image/png", 2048, true, ".png")]
    [InlineData("virus.exe", "application/octet-stream", 1024, false, "")]
    [InlineData("huge.png", "image/png", 5 * 1024 * 1024 + 1, false, "")]
    [InlineData("empty.jpg", "image/jpeg", 0, false, "")]
    [InlineData("anim.gif", "image/gif", 1024, false, "")]
    public void ValidateAvatar_ShouldEnforceJpgPngAnd5MbLimit(
        string fileName,
        string contentType,
        long sizeBytes,
        bool expectedValid,
        string expectedExt)
    {
        var (isValid, _, ext) = ProfileValidationRules.ValidateAvatar(fileName, contentType, sizeBytes);
        isValid.Should().Be(expectedValid);
        ext.Should().Be(expectedExt);
    }

    [Fact]
    public async Task UpdateProfile_ShouldPublishProfileCompletedEvent_OnlyOnFirstCompletion()
    {
        await using var db = CreateDbContext();
        db.UserProfiles.Add(new UserProfile
        {
            UserId = 101L,
            Email = "alice@example.com",
            DisplayName = "alice",
            Settings = new UserSettings { UserId = 101L }
        });
        await db.SaveChangesAsync();

        var cache = new Mock<IUserProfileCache>();
        var storage = new Mock<IAvatarStorageService>();
        var publisher = new Mock<IPublishEndpoint>();

        var service = new UserProfileAppService(
            db, cache.Object, storage.Object, publisher.Object, NullLogger<UserProfileAppService>.Instance);

        var firstUpdate = await service.UpdateProfileAsync(
            101L, new UpdateProfileRequest("Alice", "Runner", "Female", new DateOnly(1996, 3, 12), 168, 60));
        var secondUpdate = await service.UpdateProfileAsync(
            101L, new UpdateProfileRequest("Alice M", "Runner & Lifter", "Female", new DateOnly(1996, 3, 12), 168, 59));

        firstUpdate.IsSuccess.Should().BeTrue();
        firstUpdate.Value!.IsProfileCompleted.Should().BeTrue();
        secondUpdate.IsSuccess.Should().BeTrue();

        publisher.Verify(
            p => p.Publish(It.Is<ProfileCompletedEvent>(e => e.UserId == 101L && e.DisplayName == "Alice"), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task PatchSettings_ShouldUpdateOnlyNonNullFields()
    {
        await using var db = CreateDbContext();
        db.UserSettings.Add(new UserSettings
        {
            UserId = 55L,
            PreferredUnitSystem = "Metric",
            Language = "en",
            PushNotificationsEnabled = true,
            EmailNotificationsEnabled = true,
            WorkoutRemindersEnabled = true,
            DarkModeEnabled = false
        });
        await db.SaveChangesAsync();

        var service = new UserProfileAppService(
            db,
            Mock.Of<IUserProfileCache>(),
            Mock.Of<IAvatarStorageService>(),
            Mock.Of<IPublishEndpoint>(),
            NullLogger<UserProfileAppService>.Instance);

        var result = await service.PatchSettingsAsync(55L, new PatchSettingsRequest(
            PreferredUnitSystem: null,
            Language: "ar",
            PushNotificationsEnabled: null,
            EmailNotificationsEnabled: false,
            WorkoutRemindersEnabled: null,
            DarkModeEnabled: true));

        result.IsSuccess.Should().BeTrue();
        result.Value!.PreferredUnitSystem.Should().Be("Metric");
        result.Value.Language.Should().Be("ar");
        result.Value.PushNotificationsEnabled.Should().BeTrue();
        result.Value.EmailNotificationsEnabled.Should().BeFalse();
        result.Value.DarkModeEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task UserRegisteredConsumer_ShouldBeIdempotent()
    {
        await using var db = CreateDbContext();
        var idempotency = new EfEventIdempotencyStore<UserProfileDbContext>(db);
        var consumer = new UserRegisteredProfileConsumer(
            db, idempotency, NullLogger<UserRegisteredProfileConsumer>.Instance);

        var evt = UserRegisteredEvent.Create(88L, "bob@example.com", "bob");
        var ctx = Mock.Of<ConsumeContext<UserRegisteredEvent>>(c => c.Message == evt);

        await consumer.Consume(ctx);
        await consumer.Consume(ctx); // duplicate delivery

        (await db.UserProfiles.CountAsync(x => x.UserId == 88L)).Should().Be(1);
        (await db.ProcessedMessages.CountAsync(x => x.EventId == evt.EventId)).Should().Be(1);
    }

    [Fact]
    public async Task SubscriptionUpgradedAndCancelledConsumers_ShouldSyncIsPremiumCached()
    {
        await using var db = CreateDbContext();
        db.UserProfiles.Add(new UserProfile { UserId = 7L, Email = "u@example.com", DisplayName = "u" });
        await db.SaveChangesAsync();

        var cache = new Mock<IUserProfileCache>();
        var idempotency = new EfEventIdempotencyStore<UserProfileDbContext>(db);

        var upgradeConsumer = new SubscriptionUpgradedProfileConsumer(
            db, idempotency, cache.Object, NullLogger<SubscriptionUpgradedProfileConsumer>.Instance);
        var cancelConsumer = new SubscriptionCancelledProfileConsumer(
            db, idempotency, cache.Object, NullLogger<SubscriptionCancelledProfileConsumer>.Instance);

        await upgradeConsumer.Consume(Mock.Of<ConsumeContext<SubscriptionUpgradedEvent>>(
            c => c.Message == SubscriptionUpgradedEvent.Create(7L, SubscriptionTiers.Premium, DateTime.UtcNow, null)));

        var upgraded = await db.UserProfiles.FirstAsync(x => x.UserId == 7L);
        upgraded.IsPremiumCached.Should().BeTrue();
        upgraded.SubscriptionTierCached.Should().Be(SubscriptionTiers.Premium);

        await cancelConsumer.Consume(Mock.Of<ConsumeContext<SubscriptionCancelledEvent>>(
            c => c.Message == SubscriptionCancelledEvent.Create(7L, SubscriptionTiers.Premium, DateTime.UtcNow, "done")));

        var cancelled = await db.UserProfiles.FirstAsync(x => x.UserId == 7L);
        cancelled.IsPremiumCached.Should().BeFalse();
        cancelled.SubscriptionTierCached.Should().Be(SubscriptionTiers.Free);
        cache.Verify(c => c.InvalidateAsync(7L, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
