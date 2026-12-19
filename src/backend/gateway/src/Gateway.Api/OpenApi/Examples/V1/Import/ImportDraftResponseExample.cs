using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Import;
using Gateway.Api.OpenApi.Examples.V1.Apis;
using Gateway.Api.OpenApi.Examples.V1.Clusters;
using Gateway.Api.OpenApi.Examples.V1.Routes;

namespace Gateway.Api.OpenApi.Examples.V1.Import;

public sealed class ImportDraftResponseExample : IOpenApiExample<ImportDraftResponse>
{
    public ImportDraftResponse GetExample() => new()
    {
        Api = new ApiRequestExample().GetExample(),
        Cluster = new ClusterRequestExample().GetExample(),
        Routes = [new RouteRequestExample().GetExample()],
        Warnings = ["Skipped /internal/content/reindex: internal, health, Swagger, and OpenAPI paths are never published."]
    };
}
