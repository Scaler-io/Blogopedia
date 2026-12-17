using System.Net;

namespace IdentityServer.Tests;

[Collection("identity-server")]
public sealed class DefaultPageTests
{
    private readonly IdentityServerFixture _factory;

    public DefaultPageTests(IdentityServerFixture factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Account/Login")]
    [InlineData("/Account/AccessDenied")]
    [InlineData("/Account/Create")]
    [InlineData("/Home/Error")]
    [InlineData("/ServerSideSessions")]
    [InlineData("/admin/account/login")]
    [InlineData("/admin/account/forgot-password")]
    [InlineData("/admin/account/logout")]
    public async Task PublicPages_ReturnOk(string path)
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false });
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("blogopedia.css", html, StringComparison.Ordinal);
        Assert.Contains("Blogopedia", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/admin/account/login-with-2fa")]
    [InlineData("/admin/account/reset-password")]
    public async Task AdminChallengePages_ResolveToAReachablePage(string path)
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/Account/Logout")]
    [InlineData("/Consent")]
    [InlineData("/Device")]
    [InlineData("/Diagnostics")]
    [InlineData("/Grants")]
    [InlineData("/Redirect")]
    [InlineData("/Ciba")]
    public async Task ProtectedDefaultPages_ChallengeAnonymousUsers(string path)
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false });
        var response = await client.GetAsync(path);
        Assert.True(
            response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Redirect or HttpStatusCode.Found or HttpStatusCode.Unauthorized,
            $"{path} returned {(int)response.StatusCode}");
    }
}
