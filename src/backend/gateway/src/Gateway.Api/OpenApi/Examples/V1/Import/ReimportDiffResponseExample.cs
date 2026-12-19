using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Import;
using Gateway.Api.OpenApi.Examples.V1.Routes;

namespace Gateway.Api.OpenApi.Examples.V1.Import;

public sealed class ReimportDiffResponseExample : IOpenApiExample<ReimportDiffResponse>
{
    public ReimportDiffResponse GetExample() => new()
    {
        ApiId = ExampleIds.Api,
        Applied = false,
        Added = [new RouteRequestExample().GetExample()],
        Removed = [],
        Unchanged = ["content-get-api-v1-content-posts"]
    };
}
