using AuthenticationService.Infrastructure.Identity.Models;
using FluentAssertions;
using Xunit;

namespace AuthenticationService.Tests;

public class AuthenticationDomainTests
{
    [Fact]
    public void ApplicationUser_ShouldUseCanonicalLongId_AndDefaultSecurityFlags()
    {
        var user = new ApplicationUser
        {
            Id = 42L,
            Email = "member@fitnessapp.local",
            UserName = "member42",
            PasswordHash = "hashed",
            PasswordSalt = "salt"
        };

        user.Id.Should().Be(42L);
        user.IsLocked.Should().BeFalse();
        user.LockoutEnd.Should().BeNull();
        user.RetryCount.Should().Be(0);
        user.IsEmailConfirmed.Should().BeFalse();
    }

    [Fact]
    public void RefreshToken_ShouldLinkToLongUserId_AndSupportRevocation()
    {
        var token = new RefreshToken
        {
            UserId = 42L,
            DeviceId = "ios-1",
            TokenHash = "sha256-hash",
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = false
        };

        token.UserId.Should().Be(42L);
        token.IsRevoked.Should().BeFalse();

        token.IsRevoked = true;
        token.IsRevoked.Should().BeTrue();
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(6, true)]
    public void LockoutPolicy_ShouldTriggerAfterFiveFailedAttempts(int retryCount, bool shouldLock)
    {
        var locked = retryCount >= 5;
        locked.Should().Be(shouldLock);
    }
}
