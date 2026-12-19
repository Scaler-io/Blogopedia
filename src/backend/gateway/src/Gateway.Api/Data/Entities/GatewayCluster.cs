using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Forwarder;

namespace Gateway.Api.Data.Entities;

public sealed class GatewayCluster : IVersionedConfigEntity
{
    public Guid Id { get; set; }

    public string ClusterId { get; set; } = string.Empty;

    public Guid? ApiId { get; set; }

    public GatewayApi? Api { get; set; }

    public string? LoadBalancingPolicy { get; set; }

    public SessionAffinityConfig? SessionAffinity { get; set; }

    public HealthCheckConfig? HealthCheck { get; set; }

    public HttpClientConfig? HttpClient { get; set; }

    public ForwarderRequestConfig? HttpRequest { get; set; }

    public Dictionary<string, string>? Metadata { get; set; }

    public long ConfigVersion { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    public string UpdatedBy { get; set; } = string.Empty;

    public List<GatewayDestination> Destinations { get; set; } = [];

    public List<GatewayRoute> Routes { get; set; } = [];
}
