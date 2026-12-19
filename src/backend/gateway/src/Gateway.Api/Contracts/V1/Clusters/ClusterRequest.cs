using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Forwarder;

namespace Gateway.Api.Contracts.V1.Clusters;

public sealed class ClusterRequest
{
    public string ClusterId { get; set; } = string.Empty;

    public Guid? ApiId { get; set; }

    public string? LoadBalancingPolicy { get; set; }

    public SessionAffinityConfig? SessionAffinity { get; set; }

    public HealthCheckConfig? HealthCheck { get; set; }

    public HttpClientConfig? HttpClient { get; set; }

    public ForwarderRequestConfig? HttpRequest { get; set; }

    public Dictionary<string, string>? Metadata { get; set; }

    public List<DestinationRequest> Destinations { get; set; } = [];
}
