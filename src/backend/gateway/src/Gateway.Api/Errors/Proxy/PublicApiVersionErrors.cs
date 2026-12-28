using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;

namespace Gateway.Api.Errors.Proxy;

public static class PublicApiVersionErrors
{
    public const string MissingCode = "gateway.api_version_missing";
    public const string InvalidCode = "gateway.api_version_invalid";

    public static ApiError Missing() =>
        ApiError.BadRequest($"The {HeaderNames.ApiVersion} header is required for this API.", MissingCode);

    public static ApiError Invalid() =>
        ApiError.BadRequest($"The {HeaderNames.ApiVersion} header must be a version such as {ApiVersions.V1}.", InvalidCode);
}
