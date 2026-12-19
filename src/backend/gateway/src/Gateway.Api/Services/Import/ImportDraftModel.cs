using Gateway.Api.Services.Apis;
using Gateway.Api.Services.Clusters;
using Gateway.Api.Services.Routes;

namespace Gateway.Api.Services.Import;

public sealed class ImportDraftModel
{
    public ApiInput Api { get; set; } = new();

    public ClusterInput Cluster { get; set; } = new();

    public List<RouteInput> Routes { get; set; } = [];

    public List<string> Warnings { get; set; } = [];
}
