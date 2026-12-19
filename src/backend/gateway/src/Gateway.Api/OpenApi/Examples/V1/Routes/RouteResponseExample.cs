using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Routes;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.OpenApi.Examples.V1.Routes;

public sealed class RouteResponseExample : IOpenApiExample<RouteResponse>
{
    public RouteResponse GetExample() => new()
    {
        Id = ExampleIds.Route,
        ApiId = ExampleIds.Api,
        RouteId = "content-get-api-v1-content-posts-id",
        ClusterId = "content-cluster",
        Enabled = true,
        Match = new RouteMatch { Path = "/api/v1/content/posts/{id}", Methods = ["GET"] },
        AuthorizationPolicy = "anonymous",
        RateLimiterPolicy = "standard",
        TimeoutPolicy = "standard",
        ConfigVersion = 42,
        CreatedAt = ExampleIds.Timestamp,
        CreatedBy = "Blogopedia Gateway Admin",
        UpdatedAt = ExampleIds.Timestamp,
        UpdatedBy = "Blogopedia Gateway Admin"
    };
}
