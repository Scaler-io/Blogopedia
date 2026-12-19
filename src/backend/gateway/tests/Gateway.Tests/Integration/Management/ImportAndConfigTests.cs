using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Blogopedia.Contracts.Constants;
using Gateway.Api.Errors.Import;
using Gateway.Api.Services.Proxy;
using Gateway.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Tests.Integration.Management;

[Collection(GatewayCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ImportAndConfigTests(GatewayFactory factory)
{
    private readonly ManagementApi _management = new(factory);

    [Fact]
    public async Task Preview_DraftsRoutesFromTheUpstreamDocumentWithoutSavingThem()
    {
        var draft = await _management.PreviewImportAsync("Orders Preview", "/api/v1/orders-preview");

        var routes = draft["routes"]!.AsArray();
        Assert.Equal(3, routes.Count);
        Assert.Contains(routes, route => route!["match"]!["path"]!.GetValue<string>() == "/api/v1/orders-preview/orders/{id}");
        Assert.Contains(draft["warnings"]!.AsArray(), warning => warning!.GetValue<string>().Contains("/health"));
        Assert.Equal(factory.Upstream.BaseAddress.ToString(), draft["cluster"]!["destinations"]![0]!["address"]!.GetValue<string>());

        using var client = factory.CreateClient(TestTokens.GatewayAdmin());
        var stored = await ManagementApi.ReadAsync(await client.GetAsync($"{ManagementApi.BasePath}/apis?search=orders-preview"), HttpStatusCode.OK);
        Assert.Empty(stored["items"]!.AsArray());
    }

    [Fact]
    public async Task Preview_RejectsHostsOutsideTheAllowList()
    {
        using var client = factory.CreateClient(TestTokens.GatewayAdmin());

        var response = await client.PostAsJsonAsync($"{ManagementApi.BasePath}/apis/import/preview", new
        {
            openApiUrl = "http://example.com/openapi.json",
            name = "Blocked"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ImportErrors.HostNotAllowedCode, await ManagementApi.ErrorCodeAsync(response));
    }

    [Fact]
    public async Task Publish_IsReflectedInStatusAndEffectiveConfigAfterRefresh()
    {
        var apiId = await _management.ImportAndPublishAsync("Orders Live", "/api/v1/orders-live");
        await factory.RefreshConfigAsync();

        using var client = factory.CreateClient(TestTokens.Admin(Permissions.Admin.GatewayConfigRead));
        var status = await ManagementApi.ReadAsync(await client.GetAsync($"{ManagementApi.BasePath}/config/status"), HttpStatusCode.OK);
        var effective = await ManagementApi.ReadAsync(await client.GetAsync($"{ManagementApi.BasePath}/config/effective"), HttpStatusCode.OK);

        Assert.True(status["inSync"]!.GetValue<bool>());
        Assert.Null(status["lastError"]);
        var liveRoutes = effective["routes"]!.AsArray()
            .Where(route => route!["metadata"]?[GatewayRouteMetadata.ApiId]?.GetValue<string>() == apiId.ToString())
            .ToList();
        Assert.Equal(3, liveRoutes.Count);
        Assert.All(liveRoutes, route => Assert.Equal("true", route!["metadata"]![GatewayRouteMetadata.SubscriptionRequired]!.GetValue<string>()));
    }

    [Theory]
    [InlineData("default")]
    [InlineData("anonymous")]
    [InlineData("tenant:admin|perm:gateway-config:read")]
    public async Task ProxyValidator_AcceptsEveryPolicyTheImportCanSuggest(string policy)
    {
        var validator = factory.Services.GetRequiredService<IProxyConfigValidator>();
        var snapshot = new ProxyConfigSnapshot(
            [new RouteConfig { RouteId = "policy-check", ClusterId = "policy-cluster", AuthorizationPolicy = policy, Match = new RouteMatch { Path = "/policy-check" } }],
            [new ClusterConfig { ClusterId = "policy-cluster", Destinations = new Dictionary<string, DestinationConfig> { ["primary"] = new() { Address = "http://127.0.0.1:9/" } } }]);

        var errors = await validator.ValidateAsync(snapshot, CancellationToken.None);

        Assert.Empty(errors);
    }

    [Fact]
    public async Task Import_RejectsADuplicateSlug()
    {
        var draft = await _management.PreviewImportAsync("Orders Duplicate", "/api/v1/orders-duplicate");
        using var client = factory.CreateClient(TestTokens.GatewayAdmin());
        await ManagementApi.ReadAsync(await client.PostAsJsonAsync($"{ManagementApi.BasePath}/apis/import", draft), HttpStatusCode.Created);

        var second = await client.PostAsJsonAsync($"{ManagementApi.BasePath}/apis/import", JsonNode.Parse(draft.ToJsonString()));

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }
}
