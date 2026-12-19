using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Routes;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.OpenApi.Examples.V1.Routes;

public sealed class RouteRequestExample : IOpenApiExample<RouteRequest>
{
    public RouteRequest GetExample() => new()
    {
        RouteId = "content-get-api-v1-content-posts-id",
        ClusterId = "content-cluster",
        Enabled = true,
        Match = new RouteMatch { Path = "/api/v1/content/posts/{id}", Methods = ["GET"] },
        AuthorizationPolicy = "anonymous",
        RateLimiterPolicy = "standard",
        TimeoutPolicy = "standard",
        Transforms = [new Dictionary<string, string> { ["RequestHeader"] = "X-Forwarded-Prefix", ["Set"] = "/api/v1/content" }]
    };
}
