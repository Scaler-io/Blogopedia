using Blogopedia.Contracts.Http;

namespace Gateway.Api.Errors.Routes;

public static class RouteErrors
{
    public const string RouteIdTakenCode = "gateway.route_id_taken";

    public static ApiError NotFound(Guid apiId, Guid id) => ApiError.NotFound($"Route {id} was not found on API {apiId}.");

    public static ApiError RouteIdTaken(string routeId) =>
        ApiError.Conflict($"A route with id '{routeId}' already exists.", RouteIdTakenCode);

    public static ApiError ClusterNotFound(string clusterId) => ApiError.Validation(
        [new ErrorDetail { Field = "clusterId", Issue = $"Cluster '{clusterId}' does not exist." }]);
}
