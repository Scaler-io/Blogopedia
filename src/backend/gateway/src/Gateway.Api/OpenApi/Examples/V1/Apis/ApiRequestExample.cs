using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Apis;

namespace Gateway.Api.OpenApi.Examples.V1.Apis;

public sealed class ApiRequestExample : IOpenApiExample<ApiRequest>
{
    public ApiRequest GetExample() => new()
    {
        Name = "Content API",
        Slug = "content",
        Description = "Posts, categories, and tags.",
        OpenApiUrl = "http://content-service:8080/openapi/v1.json",
        BasePath = "/api/v1/content",
        SubscriptionRequired = true
    };
}
