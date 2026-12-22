namespace SubscriptionService.Domain.Entities;

public enum SubscriptionStatus
{
    Active = 1,
    Cancelled = 2,
    Expired = 3
}

public sealed class UserSubscription
{
    public long UserId { get; set; }
    public string Tier { get; set; } = "Free";
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public bool IsPremium => string.Equals(Tier, "Premium", StringComparison.OrdinalIgnoreCase)
                             && Status == SubscriptionStatus.Active
                             && (ExpiresAtUtc is null || ExpiresAtUtc > DateTime.UtcNow);

    public bool TryUpgrade(DateTime? expiresAtUtc, DateTime nowUtc)
    {
        if (IsPremium)
            return false;

        Tier = "Premium";
        Status = SubscriptionStatus.Active;
        StartedAtUtc = nowUtc;
        ExpiresAtUtc = expiresAtUtc;
        CancelledAtUtc = null;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    public bool TryCancel(DateTime nowUtc)
    {
        if (string.Equals(Tier, "Free", StringComparison.OrdinalIgnoreCase) && Status == SubscriptionStatus.Cancelled)
            return false;

        if (!string.Equals(Tier, "Premium", StringComparison.OrdinalIgnoreCase))
            return false;

        Tier = "Free";
        Status = SubscriptionStatus.Cancelled;
        CancelledAtUtc = nowUtc;
        ExpiresAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
        return true;
    }
}

public sealed class SubscriptionHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long UserId { get; set; }
    public string FromTier { get; set; } = "Free";
    public string ToTier { get; set; } = "Free";
    public string Action { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
