using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Gateway.Tests.Fixtures;

/// <summary>
/// A real Kestrel service on a loopback port. It serves an OpenAPI document and echoes
/// what Gateway forwarded, so tests can assert on the proxied request.
/// </summary>
public sealed class UpstreamServer : IAsyncDisposable
{
    public const string OpenApiPath = "/openapi.json";

    private const string OpenApiDocument = """
        {
          "openapi": "3.0.1",
          "info": { "title": "Orders", "version": "v1", "description": "Order service used by Gateway tests." },
          "paths": {
            "/api/orders": { "get": { "operationId": "ListOrders", "responses": { "200": { "description": "OK" } } } },
            "/api/orders/{id}": { "get": { "operationId": "GetOrder", "responses": { "200": { "description": "OK" } } } },
            "/api/public/ping": { "get": { "operationId": "Ping", "security": [], "responses": { "200": { "description": "OK" } } } },
            "/health": { "get": { "responses": { "200": { "description": "OK" } } } }
          }
        }
        """;

    private WebApplication? _app;

    public Uri BaseAddress { get; private set; } = new("http://127.0.0.1/");

    public Uri OpenApiUrl => new(BaseAddress, OpenApiPath);

    public async Task StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _app = builder.Build();
        _app.MapGet(OpenApiPath, () => Results.Text(OpenApiDocument, "application/json"));
        _app.MapFallback((HttpRequest request) => Results.Json(new EchoResponse(
            request.Path.Value ?? string.Empty,
            request.Headers[HeaderNames.SubscriptionId].ToString(),
            request.Headers.ContainsKey(HeaderNames.SubscriptionKey),
            request.Headers[HeaderNames.UserId].ToString())));

        await _app.StartAsync();
        BaseAddress = new Uri(_app.Urls.First().TrimEnd('/') + "/");
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}

public sealed record EchoResponse(string Path, string SubscriptionId, bool ReceivedSubscriptionKey, string UserId);
