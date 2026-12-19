using System.Text.Json;
using Blogopedia.Contracts.Http;

namespace Gateway.Api.Configuration;

public static class GatewayErrorWriter
{
    public const string RateLimitedCode = "gateway.rate_limited";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static Task WriteAsync(HttpContext context, int statusCode, string code, string message, CancellationToken cancellationToken)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        var payload = new ErrorResponse
        {
            TraceId = context.TraceIdentifier,
            Code = code,
            Message = message
        };
        return context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions), cancellationToken);
    }
}
