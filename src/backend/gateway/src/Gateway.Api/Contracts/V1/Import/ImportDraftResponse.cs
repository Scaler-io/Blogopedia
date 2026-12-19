using Gateway.Api.Contracts.V1.Apis;
using Gateway.Api.Contracts.V1.Clusters;
using Gateway.Api.Contracts.V1.Routes;

namespace Gateway.Api.Contracts.V1.Import;

public sealed class ImportDraftResponse
{
    public ApiRequest Api { get; set; } = new();

    public ClusterRequest Cluster { get; set; } = new();

    public List<RouteRequest> Routes { get; set; } = [];

    public List<string> Warnings { get; set; } = [];
}
