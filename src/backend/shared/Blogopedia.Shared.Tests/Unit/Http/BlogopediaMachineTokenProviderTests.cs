using System.Net;
using Blogopedia.Hosting;
using Blogopedia.Shared.Tests.Fixtures;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace Blogopedia.Shared.Tests.Unit.Http;

[Trait("Category", "Unit")]
public sealed class BlogopediaMachineTokenProviderTests
{
    [Fact]
    public async Task GetAccessTokenAsync_CachesTheTokenAcrossCalls()
    {
        var handler = new StubHttpMessageHandler(_ => StubHttpMessageHandler.Json(
            HttpStatusCode.OK,
            """{"access_token":"machine-token","expires_in":3600}"""));
        var provider = CreateProvider(handler);

        var first = await provider.GetAccessTokenAsync(["content.internal"]);
        var second = await provider.GetAccessTokenAsync(["content.internal"]);

        Assert.Equal("machine-token", first);
        Assert.Equal(first, second);
        Assert.Equal(1, handler.Calls);
        Assert.Equal("/connect/token", handler.LastRequest!.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task GetAccessTokenAsync_RequestsANewTokenForADifferentScopeSet()
    {
        var handler = new StubHttpMessageHandler(_ => StubHttpMessageHandler.Json(
            HttpStatusCode.OK,
            """{"access_token":"machine-token","expires_in":3600}"""));
        var provider = CreateProvider(handler);

        await provider.GetAccessTokenAsync(["content.internal"]);
        await provider.GetAccessTokenAsync(["identity.internal"]);

        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task Handler_AttachesTheCachedBearerToken()
    {
        var tokenHandler = new StubHttpMessageHandler(_ => StubHttpMessageHandler.Json(
            HttpStatusCode.OK,
            """{"access_token":"machine-token","expires_in":3600}"""));
        var provider = CreateProvider(tokenHandler);
        var downstream = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var client = new HttpClient(new BlogopediaMachineTokenHandler(provider, ["content.internal"])
        {
            InnerHandler = downstream
        });

        using var response = await client.GetAsync("http://content-service/internal/v1/content/posts/1/publication");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Bearer", downstream.LastRequest!.Headers.Authorization!.Scheme);
        Assert.Equal("machine-token", downstream.LastRequest.Headers.Authorization.Parameter);
        Assert.Equal(1, tokenHandler.Calls);
    }

    private static BlogopediaMachineTokenProvider CreateProvider(StubHttpMessageHandler handler)
    {
        var services = new ServiceCollection();
        services.AddHttpClient(BlogopediaMachineTokenProvider.TokenClientName)
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        var provider = services.BuildServiceProvider();

        return new BlogopediaMachineTokenProvider(
            provider.GetRequiredService<IHttpClientFactory>(),
            new MemoryCache(new MemoryCacheOptions()),
            new BlogopediaClientCredentialsOptions
            {
                Authority = "http://identity-server",
                ClientId = "svc-content",
                ClientSecret = "secret"
            },
            new LoggerConfiguration().CreateLogger());
    }
}
