using Blogopedia.Contracts.Http;
using Microsoft.OpenApi;

namespace Gateway.Api.Clients.OpenApi;

public interface IOpenApiDocumentClient
{
    Task<Result<OpenApiDocument>> FetchAsync(Uri url, CancellationToken cancellationToken);
}
