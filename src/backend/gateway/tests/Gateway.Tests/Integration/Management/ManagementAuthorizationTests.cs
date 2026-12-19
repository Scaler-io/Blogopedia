using System.Net;
using System.Net.Http.Json;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using Gateway.Tests.Fixtures;

namespace Gateway.Tests.Integration.Management;

[Collection(GatewayCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ManagementAuthorizationTests(GatewayFactory factory)
{
    private const string ApisPath = ManagementApi.BasePath + "/apis";

    [Fact]
    public async Task WithoutAToken_ReturnsUnauthorizedEnvelope()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(ApisPath);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(ErrorCodes.Unauthorized, await ManagementApi.ErrorCodeAsync(response));
    }

    public static TheoryData<string, string> RejectedTokens => new()
    {
        { "user tenant", TestTokens.User(Permissions.Admin.GatewayConfigRead) },
        { "admin without permission", TestTokens.Admin(Permissions.Admin.AuditRead) },
        { "machine token", TestTokens.Machine(Permissions.Admin.GatewayConfigRead) }
    };

    [Theory]
    [MemberData(nameof(RejectedTokens))]
    public async Task ReadEndpoints_RejectTokensWithoutAdminGatewayRead(string caller, string token)
    {
        using var client = factory.CreateClient(token);

        var response = await client.GetAsync(ApisPath);

        Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{caller} got {(int)response.StatusCode}");
        Assert.Equal(ErrorCodes.Forbidden, await ManagementApi.ErrorCodeAsync(response));
    }

    [Fact]
    public async Task ConfigReader_CanReadButCannotWrite()
    {
        using var client = factory.CreateClient(TestTokens.Admin(Permissions.Admin.GatewayConfigRead));

        var read = await client.GetAsync(ApisPath);
        var write = await client.PostAsJsonAsync(ApisPath, new { name = "Blocked", slug = "blocked" });
        var subscribe = await client.PostAsJsonAsync($"{ManagementApi.BasePath}/subscriptions", new { name = "Blocked", apiIds = Array.Empty<Guid>() });

        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, subscribe.StatusCode);
    }

    [Fact]
    public async Task ApiManager_CannotManageSubscriptions()
    {
        using var client = factory.CreateClient(TestTokens.Admin(Permissions.Admin.GatewayConfigRead, Permissions.Admin.GatewayApiManage));

        var response = await client.PostAsJsonAsync($"{ManagementApi.BasePath}/subscriptions", new { name = "Blocked", apiIds = Array.Empty<Guid>() });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
