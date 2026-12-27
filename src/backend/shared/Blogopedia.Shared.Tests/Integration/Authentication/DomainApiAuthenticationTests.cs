using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using Blogopedia.Shared.Tests.Fixtures;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Blogopedia.Shared.Tests.Integration.Authentication;

[Trait("Category", "Integration")]
public sealed class DomainApiAuthenticationTests : IClassFixture<DomainApiAuthenticationTests.Factory>
{
    private readonly Factory _factory;

    public DomainApiAuthenticationTests(Factory factory) => _factory = factory;

    [Fact]
    public async Task PublicRoute_AcceptsUserToken_AndRejectsMachineToken()
    {
        using var userClient = _factory.CreateClient(DomainApiTestTokens.User(Permissions.User.ProfileReadOwn));
        using var machineClient = _factory.CreateClient(DomainApiTestTokens.Machine(Clients.Content, Scopes.ContentInternal));
        using var anonymous = _factory.CreateClient();

        var user = await userClient.GetAsync("/api/v1/kit/me");
        var machine = await machineClient.GetAsync("/api/v1/kit/me");
        var missing = await anonymous.GetAsync("/api/v1/kit/me");

        Assert.Equal(HttpStatusCode.OK, user.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, machine.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);
        await AssertEnvelope(missing, ErrorCodes.Unauthorized);
    }

    [Fact]
    public async Task InternalRoute_RejectsUserToken_AndAcceptsMachineToken()
    {
        using var userClient = _factory.CreateClient(DomainApiTestTokens.User());
        using var machineClient = _factory.CreateClient(DomainApiTestTokens.Machine(Clients.Content, Scopes.ContentInternal));

        var userOnPolicy = await userClient.GetAsync("/internal/v1/kit/ping");
        var userOnAuthorize = await userClient.GetAsync("/internal/v1/kit/open");
        var userOnAnonymous = await userClient.GetAsync("/internal/v1/kit/anon");
        var machine = await machineClient.GetAsync("/internal/v1/kit/ping");
        var machineOnAnonymous = await machineClient.GetAsync("/internal/v1/kit/anon");

        Assert.Equal(HttpStatusCode.Unauthorized, userOnPolicy.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, userOnAuthorize.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, userOnAnonymous.StatusCode);
        Assert.Equal(HttpStatusCode.OK, machine.StatusCode);
        Assert.Equal(HttpStatusCode.OK, machineOnAnonymous.StatusCode);
        await AssertEnvelope(userOnAuthorize, ErrorCodes.Unauthorized);
    }

    [Fact]
    public async Task InternalRoute_RequiresScopeAndCallingClient()
    {
        using var allowed = _factory.CreateClient(
            DomainApiTestTokens.Machine(Clients.IdentityServer, Scopes.MediaInternal));
        using var wrongClient = _factory.CreateClient(
            DomainApiTestTokens.Machine(Clients.Content, Scopes.MediaInternal));
        using var wrongScope = _factory.CreateClient(
            DomainApiTestTokens.Machine(Clients.IdentityServer, Scopes.IdentityInternal));

        var ok = await allowed.PostAsync("/internal/v1/media/avatars", content: null);
        var clientDenied = await wrongClient.PostAsync("/internal/v1/media/avatars", content: null);
        var scopeDenied = await wrongScope.PostAsync("/internal/v1/media/avatars", content: null);

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, clientDenied.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, scopeDenied.StatusCode);
        await AssertEnvelope(clientDenied, ErrorCodes.Forbidden);
    }

    [Fact]
    public async Task Health_StaysAnonymous()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync(HealthPaths.Health);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task AssertEnvelope(HttpResponseMessage response, string code)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, body.RootElement.GetProperty("code").GetString());
        Assert.True(body.RootElement.TryGetProperty("traceId", out _));
        Assert.True(body.RootElement.TryGetProperty("details", out _));
    }

    public sealed class Factory : WebApplicationFactory<Program>
    {
        public HttpClient CreateClient(string? token)
        {
            var client = CreateClient();
            if (token is not null)
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            return client;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureTestServices(services =>
            {
                services.AddBlogopediaDomainApiAuthentication(
                    new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
                services.AddControllers().AddApplicationPart(typeof(DomainApiAuthController).Assembly);
                TrustTestTokens(services, BlogopediaAuthenticationSchemes.User, Audiences.BlogopediaApi);
                TrustTestTokens(services, BlogopediaAuthenticationSchemes.Machine, Audiences.BlogopediaInternal);
            });
        }

        private static void TrustTestTokens(IServiceCollection services, string scheme, string audience)
        {
            services.PostConfigure<JwtBearerOptions>(scheme, options =>
            {
                options.Authority = null;
                options.MetadataAddress = null!;
                options.ConfigurationManager = null;
                options.TokenValidationParameters.ValidIssuers = null;
                options.TokenValidationParameters.ValidIssuer = DomainApiTestTokens.Issuer;
                options.TokenValidationParameters.ValidAudience = audience;
                options.TokenValidationParameters.IssuerSigningKey = DomainApiTestTokens.SigningKey;
            });
        }
    }
}
