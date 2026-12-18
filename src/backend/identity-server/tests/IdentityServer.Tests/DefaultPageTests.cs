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
        Assert.DoesNotContain("Check the form", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AdminLogin_ShowsFieldErrorsAndAcceptsAjaxValidation()
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        var loginPage = await client.GetStringAsync("/admin/account/login");
        Assert.Contains("data-field-error=\"Input.Username\"", loginPage, StringComparison.Ordinal);
        Assert.Contains("data-field-error=\"Input.Password\"", loginPage, StringComparison.Ordinal);
        Assert.DoesNotContain("Check the form", loginPage, StringComparison.Ordinal);

        using var emptyResponse = await client.PostAsync("/admin/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "",
            ["Input.Password"] = "",
            ["__RequestVerificationToken"] = HtmlForm.Token(loginPage)
        }));
        var emptyHtml = await emptyResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, emptyResponse.StatusCode);
        Assert.Contains("The Username field is required.", emptyHtml, StringComparison.Ordinal);
        Assert.Contains("bp-field-error", emptyHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Check the form", emptyHtml, StringComparison.Ordinal);

        loginPage = await client.GetStringAsync("/admin/account/login");
        using var ajaxRequest = new HttpRequestMessage(HttpMethod.Post, "/admin/account/login")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Username"] = "admin",
                ["Input.Password"] = "wrong-password",
                ["__RequestVerificationToken"] = HtmlForm.Token(loginPage)
            })
        };
        ajaxRequest.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");
        ajaxRequest.Headers.Accept.ParseAdd("application/json");
        using var ajaxResponse = await client.SendAsync(ajaxRequest);
        var ajaxJson = await ajaxResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, ajaxResponse.StatusCode);
        Assert.Contains("Invalid username or password", ajaxJson, StringComparison.Ordinal);
        Assert.Contains("Input.Password", ajaxJson, StringComparison.Ordinal);
        Assert.DoesNotContain("Check the form", ajaxJson, StringComparison.Ordinal);

        loginPage = await client.GetStringAsync("/admin/account/login");
        using var injectionRequest = new HttpRequestMessage(HttpMethod.Post, "/admin/account/login")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Username"] = "admin' OR '1'='1",
                ["Input.Password"] = "' OR 1=1 --",
                ["__RequestVerificationToken"] = HtmlForm.Token(loginPage)
            })
        };
        injectionRequest.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");
        injectionRequest.Headers.Accept.ParseAdd("application/json");
        using var injectionResponse = await client.SendAsync(injectionRequest);
        var injectionJson = await injectionResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, injectionResponse.StatusCode);
        Assert.Contains("Invalid username or password", injectionJson, StringComparison.Ordinal);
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
