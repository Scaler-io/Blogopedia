using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Forwarder;

namespace Gateway.Api.Services.Clusters;

public sealed class ClusterModel
{
    public Guid Id { get; set; }

    public string ClusterId { get; set; } = string.Empty;

    public Guid? ApiId { get; set; }

    public string? LoadBalancingPolicy { get; set; }

    public SessionAffinityConfig? SessionAffinity { get; set; }

    public HealthCheckConfig? HealthCheck { get; set; }

    public HttpClientConfig? HttpClient { get; set; }

    public ForwarderRequestConfig? HttpRequest { get; set; }

    public Dictionary<string, string>? Metadata { get; set; }

    public List<DestinationModel> Destinations { get; set; } = [];

    public List<string> RouteIds { get; set; } = [];

    public long ConfigVersion { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    public string UpdatedBy { get; set; } = string.Empty;
}
