using System.Net;
using Blogopedia.Contracts.Constants;
using IdentityServer.Tests;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityServer.Tests.Integration.AccountReturn;

[Collection("identity-server")]
[Trait("Category", "Integration")]
public sealed class AccountReturnTests
{
    private const string SpaReturnUrl = "http://localhost:4300/posts?tab=drafts";
    private readonly IdentityServerFixture _factory;

    private string DefaultManagerPassword => _factory.SeedOptions.ContentManager.Password;

    public AccountReturnTests(IdentityServerFixture factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ManagePages_KeepSpaReturnUrl_AfterInternalNavigation()
    {
        using var client = await CreateSignedInManagerClientAsync();

        var manageHtml = await client.GetStringAsync(
            $"/admin/account/manage?returnUrl={Uri.EscapeDataString(SpaReturnUrl)}");
        Assert.Contains("bp-account-back", manageHtml, StringComparison.Ordinal);
        Assert.Contains($"href=\"{SpaReturnUrl}\"", manageHtml, StringComparison.Ordinal);

        var passwordHtml = await client.GetStringAsync("/admin/account/manage/change-password");
        Assert.Contains($"href=\"{SpaReturnUrl}\"", passwordHtml, StringComparison.Ordinal);

        var phoneHtml = await client.GetStringAsync("/admin/account/manage/phone");
        Assert.Contains($"href=\"{SpaReturnUrl}\"", phoneHtml, StringComparison.Ordinal);

        var afterIdentityNavHtml = await client.GetStringAsync(
            "/admin/account/manage?returnUrl=" + Uri.EscapeDataString("/"));
        Assert.Contains(
            $"class=\"bp-button-secondary bp-account-back\" href=\"{SpaReturnUrl}\"",
            afterIdentityNavHtml,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task ManagePages_IgnoreUnknownReturnOrigins()
    {
        using var client = await CreateSignedInManagerClientAsync();

        var manageHtml = await client.GetStringAsync(
            "/admin/account/manage?returnUrl=" + Uri.EscapeDataString("https://evil.example/phish"));

        Assert.Contains("bp-account-back", manageHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("evil.example", manageHtml, StringComparison.Ordinal);
        Assert.Contains("href=\"/\"", manageHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HomeAccountCenterLink_SendsTheCurrentIdentityPathAsReturnUrl()
    {
        using var client = await CreateSignedInManagerClientAsync();

        var homeHtml = await client.GetStringAsync("/");
        Assert.Contains("/admin/account/manage?returnUrl=", homeHtml, StringComparison.Ordinal);
    }

    private async Task<HttpClient> CreateSignedInManagerClientAsync()
    {
        var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        var loginPage = await client.GetStringAsync("/admin/account/login");
        var loginRes = await client.PostAsync("/admin/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "manager",
            ["Input.Password"] = DefaultManagerPassword,
            ["__RequestVerificationToken"] = HtmlForm.Token(loginPage)
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginRes.StatusCode);

        var twoFactorPage = await client.GetStringAsync(loginRes.Headers.Location);
        var code = await CurrentCodeAsync("manager", AdminSecurityPurposes.Login);
        var verifyRes = await client.PostAsync("/admin/account/login-with-2fa", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Code"] = code,
            ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
        }));
        Assert.Equal(HttpStatusCode.Redirect, verifyRes.StatusCode);
        return client;
    }

    private async Task<string> CurrentCodeAsync(string userName, string purpose)
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var inbox = scope.ServiceProvider.GetRequiredService<AdminTwoFactorCodeInbox>();
        var user = await users.FindByNameAsync(userName);
        Assert.NotNull(user);
        Assert.True(inbox.TryGet(user.Id, purpose, out var code));
        Assert.Matches("^[0-9]{6}$", code);
        return code;
    }
}
