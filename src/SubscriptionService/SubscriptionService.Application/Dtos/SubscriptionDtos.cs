using Shared.Results;

namespace SubscriptionService.Application.Dtos;

public sealed record SubscriptionStatusDto(
    long UserId,
    string Tier,
    string Status,
    bool IsPremium,
    DateTime StartedAtUtc,
    DateTime? ExpiresAtUtc,
    DateTime? CancelledAtUtc);

public sealed record UpgradeSubscriptionRequest(int DurationDays = 30, string? PaymentReference = null);

public sealed record CancelSubscriptionRequest(string? Reason = null);

public interface ISubscriptionService
{
    Task<Result<SubscriptionStatusDto>> GetStatusAsync(long userId, CancellationToken ct = default);
    Task<Result<SubscriptionStatusDto>> UpgradeAsync(long userId, UpgradeSubscriptionRequest request, CancellationToken ct = default);
    Task<Result<SubscriptionStatusDto>> CancelAsync(long userId, CancelSubscriptionRequest request, CancellationToken ct = default);
}
