using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Apis;
using Gateway.Api.Data.Entities;

namespace Gateway.Api.OpenApi.Examples.V1.Apis;

public sealed class ApiSummaryPageExample : IOpenApiExample<PagedResponse<ApiSummaryResponse>>
{
    public PagedResponse<ApiSummaryResponse> GetExample() => new()
    {
        Items =
        [
            new ApiSummaryResponse
            {
                Id = ExampleIds.Api,
                Name = "Content API",
                Slug = "content",
                Status = ApiStatus.Published,
                SubscriptionRequired = true,
                RouteCount = 12,
                ClusterId = "content-cluster",
                OpenApiUrl = "http://content-service:8080/openapi/v1.json",
                LastImportedAt = ExampleIds.Timestamp,
                UpdatedAt = ExampleIds.Timestamp,
                UpdatedBy = "Blogopedia Gateway Admin"
            }
        ],
        Page = 1,
        PageSize = 20,
        TotalCount = 1
    };
}
