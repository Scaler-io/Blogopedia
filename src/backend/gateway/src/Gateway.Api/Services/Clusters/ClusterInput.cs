using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Forwarder;

namespace Gateway.Api.Services.Clusters;

public sealed class ClusterInput
{
    public string ClusterId { get; set; } = string.Empty;

    public Guid? ApiId { get; set; }

    public string? LoadBalancingPolicy { get; set; }

    public SessionAffinityConfig? SessionAffinity { get; set; }

    public HealthCheckConfig? HealthCheck { get; set; }

    public HttpClientConfig? HttpClient { get; set; }

    public ForwarderRequestConfig? HttpRequest { get; set; }

    public Dictionary<string, string>? Metadata { get; set; }

    public List<DestinationInput> Destinations { get; set; } = [];
}
