using System.Net;
using Blogopedia.Contracts.Constants;
using Gateway.Api.Errors.Proxy;
using Gateway.Tests.Fixtures;

namespace Gateway.Tests.Integration.Proxy;

[Collection(GatewayCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PublicApiVersionProxyTests(GatewayFactory factory)
{
    private readonly ManagementApi _management = new(factory);

    [Fact]
    public async Task VersionlessPublicPath_RewritesToTheHeaderApiVersion()
    {
        var apiId = await _management.ImportAndPublishAsync("Orders Versionless", "/orders-versionless");
        var (_, key) = await _management.CreateSubscriptionAsync("Versionless caller", apiId);
        await factory.RefreshConfigAsync();

        using var client = factory.CreateClient(TestTokens.User());
        var response = await SendAsync(client, "/orders-versionless/orders/42", key, ApiVersions.V1);

        var echo = await ManagementApi.EchoAsync(response);
        Assert.Equal("/api/v1/orders-versionless/orders/42", echo.Path);
    }

    [Fact]
    public async Task VersionlessPublicPath_RejectsAMissingOrInvalidApiVersion()
    {
        var apiId = await _management.ImportAndPublishAsync("Orders Version Header", "/orders-version-header");
        var (_, key) = await _management.CreateSubscriptionAsync("Version header caller", apiId);
        await factory.RefreshConfigAsync();

        using var client = factory.CreateClient(TestTokens.User());
        var missing = await SendAsync(client, "/orders-version-header/orders", key, version: null);
        var invalid = await SendAsync(client, "/orders-version-header/orders", key, "v1.0");

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(PublicApiVersionErrors.MissingCode, await ManagementApi.ErrorCodeAsync(missing));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(PublicApiVersionErrors.InvalidCode, await ManagementApi.ErrorCodeAsync(invalid));
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string path, string key, string? version)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(HeaderNames.SubscriptionKey, key);
        if (version is not null)
        {
            request.Headers.Add(HeaderNames.ApiVersion, version);
        }

        return client.SendAsync(request);
    }
}
