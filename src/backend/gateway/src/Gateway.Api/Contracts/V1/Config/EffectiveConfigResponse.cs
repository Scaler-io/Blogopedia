using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.Contracts.V1.Config;

public sealed class EffectiveConfigResponse
{
    public long? LoadedVersion { get; set; }

    public IReadOnlyList<RouteConfig> Routes { get; set; } = [];

    public IReadOnlyList<ClusterConfig> Clusters { get; set; } = [];
}
