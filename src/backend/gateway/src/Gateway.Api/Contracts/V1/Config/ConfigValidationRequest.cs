using Gateway.Api.Contracts.V1.Clusters;
using Gateway.Api.Contracts.V1.Routes;

namespace Gateway.Api.Contracts.V1.Config;

public sealed class ConfigValidationRequest
{
    public List<RouteRequest> Routes { get; set; } = [];

    public List<ClusterRequest> Clusters { get; set; } = [];
}
