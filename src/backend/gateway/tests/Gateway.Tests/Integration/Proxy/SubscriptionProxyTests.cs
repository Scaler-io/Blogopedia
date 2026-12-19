using System.Net;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using Gateway.Api.Errors.Subscriptions;
using Gateway.Tests.Fixtures;

namespace Gateway.Tests.Integration.Proxy;

[Collection(GatewayCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SubscriptionProxyTests(GatewayFactory factory)
{
    private readonly ManagementApi _management = new(factory);

    [Fact]
    public async Task PublishedApi_ProxiesWithAValidKeyAndUserToken()
    {
        var apiId = await _management.ImportAndPublishAsync("Orders Flow", "/api/v1/orders-flow");
        var (subscriptionId, key) = await _management.CreateSubscriptionAsync("Flow caller", apiId);
        await factory.RefreshConfigAsync();

        using var client = factory.CreateClient(TestTokens.User());
        var response = await SendAsync(client, "/api/v1/orders-flow/orders/42", key);

        var echo = await ManagementApi.EchoAsync(response);
        Assert.Equal("/api/orders/42", echo.Path);
        Assert.Equal(subscriptionId.ToString(), echo.SubscriptionId);
        Assert.False(echo.ReceivedSubscriptionKey);
        Assert.False(string.IsNullOrEmpty(echo.UserId));
    }

    [Fact]
    public async Task AnonymousOperation_NeedsOnlyTheSubscriptionKey()
    {
        var apiId = await _management.ImportAndPublishAsync("Orders Public", "/api/v1/orders-public");
        var (_, key) = await _management.CreateSubscriptionAsync("Public caller", apiId);
        await factory.RefreshConfigAsync();

        using var client = factory.CreateClient();
        var echo = await ManagementApi.EchoAsync(await SendAsync(client, "/api/v1/orders-public/public/ping", key));

        Assert.Equal("/api/public/ping", echo.Path);
    }

    [Fact]
    public async Task DefaultPolicyRoute_RejectsCallsWithoutAUserToken()
    {
        var apiId = await _management.ImportAndPublishAsync("Orders Auth", "/api/v1/orders-auth");
        var (_, key) = await _management.CreateSubscriptionAsync("Auth caller", apiId);
        await factory.RefreshConfigAsync();

        using var anonymous = factory.CreateClient();
        using var machine = factory.CreateClient(TestTokens.Machine(Permissions.Admin.GatewayConfigRead));
        var withoutToken = await SendAsync(anonymous, "/api/v1/orders-auth/orders", key);
        var withMachineToken = await SendAsync(machine, "/api/v1/orders-auth/orders", key);

        Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);
        Assert.Equal(ErrorCodes.Unauthorized, await ManagementApi.ErrorCodeAsync(withoutToken));
        Assert.Equal(HttpStatusCode.Forbidden, withMachineToken.StatusCode);
        Assert.Equal(ErrorCodes.Forbidden, await ManagementApi.ErrorCodeAsync(withMachineToken));
    }

    [Fact]
    public async Task MissingOrUnknownKey_IsRejectedBeforeAuthorization()
    {
        await _management.ImportAndPublishAsync("Orders Keys", "/api/v1/orders-keys");
        await factory.RefreshConfigAsync();

        using var client = factory.CreateClient(TestTokens.User());
        var missing = await SendAsync(client, "/api/v1/orders-keys/orders", key: null);
        var unknown = await SendAsync(client, "/api/v1/orders-keys/orders", "bgk_not-a-real-key");

        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);
        Assert.Equal(SubscriptionErrors.KeyMissingCode, await ManagementApi.ErrorCodeAsync(missing));
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(SubscriptionErrors.KeyInvalidCode, await ManagementApi.ErrorCodeAsync(unknown));
    }

    [Fact]
    public async Task KeyForAnotherApiOrSuspendedSubscription_IsForbidden()
    {
        var ordersId = await _management.ImportAndPublishAsync("Orders Scope", "/api/v1/orders-scope");
        var otherId = await _management.ImportAndPublishAsync("Orders Other", "/api/v1/orders-other");
        var (_, otherKey) = await _management.CreateSubscriptionAsync("Other caller", otherId);
        var (suspendedId, suspendedKey) = await _management.CreateSubscriptionAsync("Suspended caller", ordersId);
        await _management.SuspendAsync(suspendedId);
        await factory.RefreshConfigAsync();

        using var client = factory.CreateClient(TestTokens.User());
        var wrongApi = await SendAsync(client, "/api/v1/orders-scope/orders", otherKey);
        var suspended = await SendAsync(client, "/api/v1/orders-scope/orders", suspendedKey);

        Assert.Equal(HttpStatusCode.Forbidden, wrongApi.StatusCode);
        Assert.Equal(SubscriptionErrors.NotAuthorizedCode, await ManagementApi.ErrorCodeAsync(wrongApi));
        Assert.Equal(HttpStatusCode.Forbidden, suspended.StatusCode);
        Assert.Equal(SubscriptionErrors.NotAuthorizedCode, await ManagementApi.ErrorCodeAsync(suspended));
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string path, string? key)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (key is not null)
        {
            request.Headers.Add(HeaderNames.SubscriptionKey, key);
        }

        return client.SendAsync(request);
    }
}
