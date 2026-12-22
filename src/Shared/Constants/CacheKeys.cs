namespace Shared.Constants;

public static class CacheKeys
{
    public static string RateLimitAnonymous(string ipAddress) => $"rl:anon:{ipAddress}";
    public static string RateLimitUser(long userId, string tier) => $"rl:user:{tier.ToLowerInvariant()}:{userId}";
    public static string UserSubscriptionTier(long userId) => $"sub:tier:{userId}";
    public static string OtpResendCooldown(string email) => $"auth:otp:cooldown:{email.Trim().ToLowerInvariant()}";
    public static string UserProfile(long userId) => $"profile:{userId}";
    public static string FitnessMetrics(long userId) => $"fce:metrics:{userId}";
}
