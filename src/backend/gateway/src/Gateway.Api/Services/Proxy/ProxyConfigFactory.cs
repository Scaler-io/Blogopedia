using Gateway.Api.Data.Entities;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.Services.Proxy;

public static class ProxyConfigFactory
{
    public static ProxyConfigSnapshot Build(IReadOnlyCollection<GatewayRoute> routes)
    {
        var routeConfigs = routes
            .Select(route => ToRouteConfig(route, route.Cluster!.ClusterId, route.ApiId, route.Api!.SubscriptionRequired))
            .ToList();
        var clusterConfigs = routes
            .Select(route => route.Cluster!)
            .DistinctBy(cluster => cluster.Id)
            .Select(ToClusterConfig)
            .ToList();
        return new ProxyConfigSnapshot(routeConfigs, clusterConfigs);
    }

    public static RouteConfig ToRouteConfig(GatewayRoute route, string clusterId, Guid apiId, bool subscriptionRequired)
    {
        var metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in route.Metadata ?? [])
        {
            if (!key.StartsWith(GatewayRouteMetadata.Prefix, StringComparison.OrdinalIgnoreCase))
            {
                metadata[key] = value;
            }
        }

        metadata[GatewayRouteMetadata.ApiId] = apiId.ToString();
        metadata[GatewayRouteMetadata.SubscriptionRequired] = subscriptionRequired ? "true" : "false";

        return new RouteConfig
        {
            RouteId = route.RouteId,
            ClusterId = clusterId,
            Order = route.Order,
            Match = route.Match,
            AuthorizationPolicy = route.AuthorizationPolicy,
            CorsPolicy = route.CorsPolicy,
            RateLimiterPolicy = route.RateLimiterPolicy,
            TimeoutPolicy = route.TimeoutPolicy,
            Timeout = route.Timeout,
            MaxRequestBodySize = route.MaxRequestBodySize,
            OutputCachePolicy = route.OutputCachePolicy,
            Transforms = route.Transforms?
                .Select(transform => (IReadOnlyDictionary<string, string>)new Dictionary<string, string>(transform, StringComparer.OrdinalIgnoreCase))
                .ToList(),
            Metadata = metadata
        };
    }

    public static ClusterConfig ToClusterConfig(GatewayCluster cluster) => new()
    {
        ClusterId = cluster.ClusterId,
        LoadBalancingPolicy = cluster.LoadBalancingPolicy,
        SessionAffinity = cluster.SessionAffinity,
        HealthCheck = cluster.HealthCheck,
        HttpClient = cluster.HttpClient,
        HttpRequest = cluster.HttpRequest,
        Metadata = cluster.Metadata,
        Destinations = cluster.Destinations.ToDictionary(
            destination => destination.Name,
            destination => new DestinationConfig
            {
                Address = destination.Address,
                Health = destination.Health,
                Host = destination.Host,
                Metadata = destination.Metadata
            },
            StringComparer.OrdinalIgnoreCase)
    };
}
