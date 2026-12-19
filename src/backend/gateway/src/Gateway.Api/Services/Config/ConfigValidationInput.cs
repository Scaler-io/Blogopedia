using Gateway.Api.Services.Clusters;
using Gateway.Api.Services.Routes;

namespace Gateway.Api.Services.Config;

public sealed class ConfigValidationInput
{
    public List<RouteInput> Routes { get; set; } = [];

    public List<ClusterInput> Clusters { get; set; } = [];
}
