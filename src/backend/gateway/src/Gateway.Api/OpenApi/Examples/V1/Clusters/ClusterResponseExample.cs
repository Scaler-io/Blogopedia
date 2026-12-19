using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Clusters;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.OpenApi.Examples.V1.Clusters;

public sealed class ClusterResponseExample : IOpenApiExample<ClusterResponse>
{
    public ClusterResponse GetExample() => new()
    {
        Id = ExampleIds.Cluster,
        ClusterId = "content-cluster",
        ApiId = ExampleIds.Api,
        LoadBalancingPolicy = "PowerOfTwoChoices",
        HealthCheck = new HealthCheckConfig
        {
            Passive = new PassiveHealthCheckConfig { Enabled = true },
            Active = new ActiveHealthCheckConfig { Enabled = false, Path = "/health" }
        },
        Destinations =
        [
            new DestinationResponse { Id = ExampleIds.Destination, Name = "primary", Address = "http://content-service:8080/" }
        ],
        RouteIds = ["content-get-api-v1-content-posts-id"],
        ConfigVersion = 42,
        CreatedAt = ExampleIds.Timestamp,
        CreatedBy = "Blogopedia Gateway Admin",
        UpdatedAt = ExampleIds.Timestamp,
        UpdatedBy = "Blogopedia Gateway Admin"
    };
}
