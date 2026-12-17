using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Blogopedia.Hosting;

internal sealed class OpenApiInfoDocumentTransformer(OpenApiOptions openApi) : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info.Title = openApi.Title;
        document.Info.Version = context.DocumentName;
        if (!string.IsNullOrWhiteSpace(openApi.Description))
        {
            document.Info.Description = openApi.Description;
        }

        return Task.CompletedTask;
    }
}
