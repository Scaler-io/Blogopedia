using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.Services.Proxy;

public sealed class ProxyConfigValidator(IConfigValidator configValidator) : IProxyConfigValidator
{
    public async Task<IReadOnlyList<string>> ValidateAsync(ProxyConfigSnapshot snapshot, CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        var clusterIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var cluster in snapshot.Clusters)
        {
            if (!clusterIds.Add(cluster.ClusterId))
            {
                errors.Add($"Cluster '{cluster.ClusterId}' is defined more than once.");
                continue;
            }

            foreach (var error in await configValidator.ValidateClusterAsync(cluster))
            {
                errors.Add($"Cluster '{cluster.ClusterId}': {error.Message}");
            }
        }

        var routeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var route in snapshot.Routes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!routeIds.Add(route.RouteId))
            {
                errors.Add($"Route '{route.RouteId}' is defined more than once.");
                continue;
            }

            if (route.ClusterId is null || !clusterIds.Contains(route.ClusterId))
            {
                errors.Add($"Route '{route.RouteId}' references unknown cluster '{route.ClusterId}'.");
            }

            foreach (var error in await configValidator.ValidateRouteAsync(route))
            {
                errors.Add($"Route '{route.RouteId}': {error.Message}");
            }
        }

        return errors;
    }
}
