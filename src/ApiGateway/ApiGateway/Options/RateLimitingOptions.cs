namespace ApiGateway.Options;

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public int AnonymousPerHour { get; set; } = 50;
    public int FreePerHour { get; set; } = 500;
    public int PremiumPerHour { get; set; } = 2000;
    public int WindowSeconds { get; set; } = 3600;
    public bool UseInMemoryFallback { get; set; } = true;
}
