using Blogopedia.Contracts.Http;

namespace Gateway.Api.Errors.Import;

public static class ImportErrors
{
    public const string HostNotAllowedCode = "gateway.openapi_host_not_allowed";
    public const string FetchFailedCode = "gateway.openapi_fetch_failed";
    public const string DocumentInvalidCode = "gateway.openapi_document_invalid";
    public const string NoOpenApiUrlCode = "gateway.api_has_no_openapi_url";

    public static ApiError HostNotAllowed(string host) =>
        ApiError.BadRequest($"Host '{host}' is not in Gateway:OpenApiImport:AllowedHosts.", HostNotAllowedCode);

    public static ApiError FetchFailed(string reason) =>
        ApiError.BadRequest($"The OpenAPI document could not be downloaded: {reason}", FetchFailedCode);

    public static ApiError DocumentInvalid(string reason) =>
        ApiError.BadRequest($"The OpenAPI document is not valid: {reason}", DocumentInvalidCode);

    public static ApiError NoOpenApiUrl(Guid apiId) =>
        ApiError.Conflict($"API {apiId} has no OpenAPI URL to reimport from.", NoOpenApiUrlCode);
}
