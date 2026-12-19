using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Import;
using Gateway.Api.Services.Import;

namespace Gateway.Api.OpenApi.Examples.V1.Import;

public sealed class ImportPreviewRequestExample : IOpenApiExample<ImportPreviewRequest>
{
    public ImportPreviewRequest GetExample() => new()
    {
        OpenApiUrl = "http://content-service:8080/openapi/v1.json",
        Name = "Content API",
        RouteMode = RouteMode.Operation,
        DefaultAuthPolicy = "default"
    };
}
