namespace Shared.Constants;

public static class SubscriptionTiers
{
    public const string Free = "Free";
    public const string Premium = "Premium";

    public static bool IsValid(string? tier)
        => string.Equals(tier, Free, StringComparison.OrdinalIgnoreCase)
           || string.Equals(tier, Premium, StringComparison.OrdinalIgnoreCase);

    public static string Normalize(string? tier)
        => string.Equals(tier, Premium, StringComparison.OrdinalIgnoreCase) ? Premium : Free;
}
