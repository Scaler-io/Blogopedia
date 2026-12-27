using System.Text.Json;
using Blogopedia.Contracts.Http;
using Microsoft.AspNetCore.Http;

namespace Blogopedia.Hosting;

internal static class BlogopediaAuthenticationErrorWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task WriteAsync(HttpContext context, ApiError error, CancellationToken cancellationToken)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.StatusCode = ApiErrorResponses.StatusCodeFor(error.Type);
        context.Response.ContentType = "application/json";
        var payload = ApiErrorResponses.Create(error, context.TraceIdentifier);
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions), cancellationToken);
    }
}
