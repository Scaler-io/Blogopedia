using Blogopedia.Contracts.Http;

namespace Gateway.Api.Errors.Clusters;

public static class ClusterErrors
{
    public const string ClusterIdTakenCode = "gateway.cluster_id_taken";
    public const string InUseCode = "gateway.cluster_in_use";

    public static ApiError NotFound(Guid id) => ApiError.NotFound($"Cluster {id} was not found.");

    public static ApiError ClusterIdTaken(string clusterId) =>
        ApiError.Conflict($"A cluster with id '{clusterId}' already exists.", ClusterIdTakenCode);

    public static ApiError InUse(string clusterId, int routeCount) =>
        ApiError.Conflict($"Cluster '{clusterId}' is still used by {routeCount} route(s).", InUseCode);

    public static ApiError ApiNotFound(Guid apiId) => ApiError.Validation(
        [new ErrorDetail { Field = "apiId", Issue = $"API {apiId} does not exist." }]);
}
