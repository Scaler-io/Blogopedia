using System.Net;
using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IdentityServer.Tests;

[Collection("identity-server")]
public sealed class HealthEndpointTests
{
    private readonly IdentityServerFixture _factory;

    public HealthEndpointTests(IdentityServerFixture factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync(HealthPaths.Health);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Swagger_IsDisabled()
    {
        using var client = _factory.CreateClient();
        var swagger = await client.GetAsync("/swagger/index.html");
        var openApi = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.NotFound, swagger.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, openApi.StatusCode);
    }

    [Fact]
    public async Task Discovery_ReturnsIssuerAndTokenEndpoint()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/.well-known/openid-configuration");
        var json = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, json);
        Assert.Contains("\"issuer\"", json, StringComparison.Ordinal);
        Assert.Contains("/connect/token", json, StringComparison.Ordinal);
    }
}
