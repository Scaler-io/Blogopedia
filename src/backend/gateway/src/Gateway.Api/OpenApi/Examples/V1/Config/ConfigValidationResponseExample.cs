using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Config;

namespace Gateway.Api.OpenApi.Examples.V1.Config;

public sealed class ConfigValidationResponseExample : IOpenApiExample<ConfigValidationResponse>
{
    public ConfigValidationResponse GetExample() => new()
    {
        IsValid = false,
        RouteCount = 26,
        ClusterCount = 3,
        Errors = ["Route 'content-get-api-v1-content-posts': Authorization policy 'tenant:staff' not found."]
    };
}
