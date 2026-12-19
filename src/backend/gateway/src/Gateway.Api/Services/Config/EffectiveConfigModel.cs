using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.Services.Config;

public sealed class EffectiveConfigModel
{
    public long? LoadedVersion { get; set; }

    public IReadOnlyList<RouteConfig> Routes { get; set; } = [];

    public IReadOnlyList<ClusterConfig> Clusters { get; set; } = [];
}
