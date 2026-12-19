using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Gateway.Api.Configuration;

namespace Gateway.Tests.Fixtures;

/// <summary>Drives the management API the same way the Gateway SPA does.</summary>
public sealed class ManagementApi(GatewayFactory factory)
{
    public const string BasePath = "/api/v1/gateway";

    private readonly HttpClient _client = factory.CreateClient(TestTokens.GatewayAdmin());

    public async Task<JsonObject> PreviewImportAsync(string name, string pathPrefix)
    {
        var response = await _client.PostAsJsonAsync($"{BasePath}/apis/import/preview", new
        {
            openApiUrl = factory.Upstream.OpenApiUrl.ToString(),
            name,
            routeMode = "Operation",
            pathPrefix
        });
        return await ReadAsync(response, HttpStatusCode.OK);
    }

    public async Task<Guid> ImportAndPublishAsync(string name, string pathPrefix)
    {
        var draft = await PreviewImportAsync(name, pathPrefix);
        var saved = await ReadAsync(await _client.PostAsJsonAsync($"{BasePath}/apis/import", draft), HttpStatusCode.Created);
        var apiId = saved["id"]!.GetValue<Guid>();
        await ReadAsync(await _client.PostAsync($"{BasePath}/apis/{apiId}/publish", null), HttpStatusCode.OK);
        return apiId;
    }

    public async Task<(Guid Id, string PrimaryKey)> CreateSubscriptionAsync(string name, params Guid[] apiIds)
    {
        var created = await ReadAsync(
            await _client.PostAsJsonAsync($"{BasePath}/subscriptions", new { name, apiIds }),
            HttpStatusCode.Created);
        return (created["subscription"]!["id"]!.GetValue<Guid>(), created["primaryKey"]!.GetValue<string>());
    }

    public async Task SuspendAsync(Guid subscriptionId) =>
        await ReadAsync(await _client.PostAsync($"{BasePath}/subscriptions/{subscriptionId}/suspend", null), HttpStatusCode.OK);

    public static async Task<JsonObject> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Expected {(int)expected} but got {(int)response.StatusCode}: {body}");
        return JsonNode.Parse(body)!.AsObject();
    }

    public static async Task<string?> ErrorCodeAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        return string.IsNullOrWhiteSpace(body) ? null : JsonNode.Parse(body)?["code"]?.GetValue<string>();
    }

    public static async Task<EchoResponse> EchoAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected 200 from upstream but got {(int)response.StatusCode}: {body}");
        return JsonSerializer.Deserialize<EchoResponse>(body, GatewayJson.Options)!;
    }
}
