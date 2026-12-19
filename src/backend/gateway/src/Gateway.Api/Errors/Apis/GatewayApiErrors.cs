using Blogopedia.Contracts.Http;

namespace Gateway.Api.Errors.Apis;

public static class GatewayApiErrors
{
    public const string SlugTakenCode = "gateway.api_slug_taken";
    public const string NoRoutesCode = "gateway.api_has_no_routes";
    public const string ConcurrencyCode = "gateway.api_changed";

    public static ApiError NotFound(Guid id) => ApiError.NotFound($"API {id} was not found.");

    public static ApiError SlugTaken(string slug) => ApiError.Conflict($"An API with slug '{slug}' already exists.", SlugTakenCode);

    public static ApiError NoRoutes(Guid id) =>
        ApiError.Conflict($"API {id} has no enabled routes to publish.", NoRoutesCode);

    public static ApiError Changed(Guid id) =>
        ApiError.Conflict($"API {id} was changed by another request. Reload and try again.", ConcurrencyCode);
}
