namespace ApiGateway.Options;

public sealed class GatewayJwtOptions
{
    public const string SectionName = "JwtOptions";

    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    // Backwards-compatible fallback for existing services using the "Audiance" key
    public string? Audiance { get; set; }

    public string ResolvedAudience => !string.IsNullOrWhiteSpace(Audience) ? Audience : Audiance ?? string.Empty;
}
