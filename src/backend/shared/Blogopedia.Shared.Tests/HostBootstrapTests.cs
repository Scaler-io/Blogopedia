using System.Net;
using System.Text.Json;
using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Blogopedia.Shared.Tests;

public sealed class HostBootstrapTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public HostBootstrapTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
    }

    [Fact]
    public async Task ContentApi_ExposesHealthAndDevelopmentSwagger()
    {
        using var client = _factory.CreateClient();

        var health = await client.GetAsync(HealthPaths.Health);
        var swagger = await client.GetAsync("/swagger/index.html");
        var openApi = await client.GetAsync("/openapi/v1.json");
        var missingVersion = await client.GetAsync("/openapi/v2.json");

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
        Assert.Equal(HttpStatusCode.OK, openApi.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingVersion.StatusCode);

        using var document = JsonDocument.Parse(await openApi.Content.ReadAsStringAsync());
        Assert.Equal("Blogopedia Content API", document.RootElement.GetProperty("info").GetProperty("title").GetString());
        Assert.Equal("v1", document.RootElement.GetProperty("info").GetProperty("version").GetString());
        Assert.True(document.RootElement.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
    }
}
