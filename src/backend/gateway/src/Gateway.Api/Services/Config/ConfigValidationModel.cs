namespace Gateway.Api.Services.Config;

public sealed class ConfigValidationModel
{
    public bool IsValid { get; set; }

    public int RouteCount { get; set; }

    public int ClusterCount { get; set; }

    public List<string> Errors { get; set; } = [];
}
