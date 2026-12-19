namespace Gateway.Api.Contracts.V1.Config;

public sealed class ConfigValidationResponse
{
    public bool IsValid { get; set; }

    public int RouteCount { get; set; }

    public int ClusterCount { get; set; }

    public List<string> Errors { get; set; } = [];
}
