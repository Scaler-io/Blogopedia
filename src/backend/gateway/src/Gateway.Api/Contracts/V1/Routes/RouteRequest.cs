using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.Contracts.V1.Routes;

public sealed class RouteRequest
{
    public string RouteId { get; set; } = string.Empty;

    public string ClusterId { get; set; } = string.Empty;

    public int? Order { get; set; }

    public bool Enabled { get; set; } = true;

    public RouteMatch Match { get; set; } = new();

    public string? AuthorizationPolicy { get; set; }

    public string? CorsPolicy { get; set; }

    public string? RateLimiterPolicy { get; set; }

    public string? TimeoutPolicy { get; set; }

    public TimeSpan? Timeout { get; set; }

    public long? MaxRequestBodySize { get; set; }

    public string? OutputCachePolicy { get; set; }

    public List<Dictionary<string, string>>? Transforms { get; set; }

    public Dictionary<string, string>? Metadata { get; set; }
}
