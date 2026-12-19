using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Clusters;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.OpenApi.Examples.V1.Clusters;

public sealed class ClusterRequestExample : IOpenApiExample<ClusterRequest>
{
    public ClusterRequest GetExample() => new()
    {
        ClusterId = "content-cluster",
        ApiId = ExampleIds.Api,
        LoadBalancingPolicy = "PowerOfTwoChoices",
        HealthCheck = new HealthCheckConfig
        {
            Passive = new PassiveHealthCheckConfig { Enabled = true },
            Active = new ActiveHealthCheckConfig { Enabled = true, Path = "/health", Interval = TimeSpan.FromSeconds(10) }
        },
        Destinations = [new DestinationRequest { Name = "primary", Address = "http://content-service:8080/" }]
    };
}
