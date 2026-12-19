using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Apis;
using Gateway.Api.Data.Entities;
using Gateway.Api.OpenApi.Examples.V1.Clusters;
using Gateway.Api.OpenApi.Examples.V1.Routes;

namespace Gateway.Api.OpenApi.Examples.V1.Apis;

public sealed class ApiDetailResponseExample : IOpenApiExample<ApiDetailResponse>
{
    public ApiDetailResponse GetExample() => new()
    {
        Id = ExampleIds.Api,
        Name = "Content API",
        Slug = "content",
        Description = "Posts, categories, and tags.",
        OpenApiUrl = "http://content-service:8080/openapi/v1.json",
        BasePath = "/api/v1/content",
        Status = ApiStatus.Published,
        SubscriptionRequired = true,
        LastImportedAt = ExampleIds.Timestamp,
        ConfigVersion = 42,
        CreatedAt = ExampleIds.Timestamp,
        CreatedBy = "Blogopedia Gateway Admin",
        UpdatedAt = ExampleIds.Timestamp,
        UpdatedBy = "Blogopedia Gateway Admin",
        Clusters = [new ClusterResponseExample().GetExample()],
        Routes = [new RouteResponseExample().GetExample()]
    };
}
