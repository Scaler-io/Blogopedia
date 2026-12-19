using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.Data.Entities;

public sealed class GatewayRoute : IVersionedConfigEntity
{
    public Guid Id { get; set; }

    public string RouteId { get; set; } = string.Empty;

    public Guid ApiId { get; set; }

    public GatewayApi? Api { get; set; }

    public Guid GatewayClusterId { get; set; }

    public GatewayCluster? Cluster { get; set; }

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

    public long ConfigVersion { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    public string UpdatedBy { get; set; } = string.Empty;
}
