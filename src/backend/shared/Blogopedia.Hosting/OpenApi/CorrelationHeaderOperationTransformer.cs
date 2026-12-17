using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Blogopedia.Hosting;

internal sealed class CorrelationHeaderOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        OpenApiHeaderOperationTransformer.AddHeader(
            operation,
            HeaderNames.CorrelationId,
            "Optional correlation id. Hosting generates one when the caller omits it.",
            required: false);

        return Task.CompletedTask;
    }
}
