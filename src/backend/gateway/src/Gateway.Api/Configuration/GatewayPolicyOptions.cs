namespace Gateway.Api.Configuration;

public sealed class GatewayPolicyOptions
{
    public const string SectionName = "Gateway:Policies";

    public Dictionary<string, CorsPolicySettings> Cors { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, RateLimitPolicySettings> RateLimiting { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, int> TimeoutSeconds { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, int> OutputCacheSeconds { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
