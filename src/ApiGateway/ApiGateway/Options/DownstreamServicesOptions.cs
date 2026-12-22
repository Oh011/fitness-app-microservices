namespace ApiGateway.Options;

public sealed class DownstreamServicesOptions
{
    public const string SectionName = "DownstreamHealth";

    public Dictionary<string, string> Endpoints { get; set; } = new();
}
