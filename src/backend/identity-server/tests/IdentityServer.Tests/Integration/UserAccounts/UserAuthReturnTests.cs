using System.Net;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityServer.Tests.Integration.UserAccounts;

[Collection("identity-server")]
[Trait("Category", "Integration")]
public sealed class UserAuthReturnTests
{
    private const string Password = "Blogopedia-User-1!";
    private const string UserWebReturnUrl = "http://localhost:4301/studio?tab=drafts";
    private readonly IdentityServerFixture _factory;

    public UserAuthReturnTests(IdentityServerFixture factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task RegisterConfirmSignIn_ReturnsThroughUserWebLogin()
    {
        var email = UniqueEmail("return");
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        publisher.Clear();

        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAsync(client, email, UserWebReturnUrl);

        var confirmation = publisher.Messages.OfType<UserEmailConfirmationRequested>().Last(message => message.Email == email);
        Assert.Contains($"{UserAuthReturnRules.TicketQueryName}=", confirmation.ConfirmationUrl, StringComparison.Ordinal);
        Assert.DoesNotContain("evil.example", confirmation.ConfirmationUrl, StringComparison.Ordinal);

        var confirmResponse = await client.GetAsync(ToLocalPath(confirmation.ConfirmationUrl));
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);
        var confirmHtml = await confirmResponse.Content.ReadAsStringAsync();
        Assert.Contains("You can sign in now", confirmHtml, StringComparison.Ordinal);
        Assert.Contains($"{UserAuthReturnRules.TicketQueryName}=", confirmHtml, StringComparison.Ordinal);

        var loginResponse = await LoginAsync(client, email, Password);
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        var location = loginResponse.Headers.Location?.OriginalString ?? string.Empty;
        Assert.Contains("/auth/login", location, StringComparison.Ordinal);
        Assert.Contains("returnUrl=", location, StringComparison.Ordinal);
        Assert.Contains(Uri.EscapeDataString("/studio?tab=drafts"), location, StringComparison.Ordinal);
        Assert.DoesNotContain("evil.example", location, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TamperedReturnValues_AreDiscarded()
    {
        var email = UniqueEmail("tamper");
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        publisher.Clear();

        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        var registerPage = await client.GetStringAsync(
            "/user/account/register?returnUrl=" + Uri.EscapeDataString("https://evil.example/phish"));
        Assert.DoesNotContain("evil.example", registerPage, StringComparison.Ordinal);

        await RegisterAsync(client, email, "https://evil.example/phish");
        var confirmation = publisher.Messages.OfType<UserEmailConfirmationRequested>().Last(message => message.Email == email);
        var tampered = ReplaceRid(ToLocalPath(confirmation.ConfirmationUrl), "tampered-rid");
        var confirmHtml = await client.GetStringAsync(tampered);
        Assert.Contains("You can sign in now", confirmHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("evil.example", confirmHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("tampered-rid", confirmHtml, StringComparison.Ordinal);

        var loginResponse = await LoginAsync(client, email, Password);
        var location = loginResponse.Headers.Location?.OriginalString ?? string.Empty;
        Assert.Contains("/auth/login", location, StringComparison.Ordinal);
        Assert.DoesNotContain("evil.example", location, StringComparison.Ordinal);
        Assert.DoesNotContain("/admin/", location, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AccountCenter_BackReturnsToUserWeb()
    {
        var email = UniqueEmail("manage");
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        publisher.Clear();

        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAsync(client, email, UserWebReturnUrl);
        var confirmation = publisher.Messages.OfType<UserEmailConfirmationRequested>().Last(message => message.Email == email);
        await client.GetAsync(ToLocalPath(confirmation.ConfirmationUrl));
        await LoginAsync(client, email, Password);

        var manageHtml = await client.GetStringAsync(
            "/user/account/manage?returnUrl=" + Uri.EscapeDataString(UserWebReturnUrl));
        Assert.Contains("bp-account-back", manageHtml, StringComparison.Ordinal);
        Assert.Contains($"href=\"{UserWebReturnUrl}\"", manageHtml, StringComparison.Ordinal);

        var passwordHtml = await client.GetStringAsync("/user/account/manage/change-password");
        Assert.Contains($"href=\"{UserWebReturnUrl}\"", passwordHtml, StringComparison.Ordinal);

        var evilHtml = await client.GetStringAsync(
            "/user/account/manage?returnUrl=" + Uri.EscapeDataString("https://evil.example/phish"));
        Assert.DoesNotContain("evil.example", evilHtml, StringComparison.Ordinal);
        Assert.Contains($"href=\"{UserWebReturnUrl}\"", evilHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UserTenantSession_CannotStayOnIdentityHomeOrGrants()
    {
        var email = UniqueEmail("ops");
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        publisher.Clear();

        using var anonymous = _factory.CreateClient(new() { AllowAutoRedirect = false });
        var home = await anonymous.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, home.StatusCode);

        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAsync(client, email, UserWebReturnUrl);
        var confirmation = publisher.Messages.OfType<UserEmailConfirmationRequested>().Last(message => message.Email == email);
        await client.GetAsync(ToLocalPath(confirmation.ConfirmationUrl));
        await LoginAsync(client, email, Password);

        var identityHome = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, identityHome.StatusCode);
        Assert.Contains("localhost:4301", identityHome.Headers.Location?.OriginalString, StringComparison.Ordinal);

        var grants = await client.GetAsync("/grants");
        Assert.Equal(HttpStatusCode.NotFound, grants.StatusCode);
    }

    private static async Task RegisterAsync(HttpClient client, string email, string returnUrl)
    {
        var page = await client.GetStringAsync(
            "/user/account/register?returnUrl=" + Uri.EscapeDataString(returnUrl));
        var response = await client.PostAsync(
            "/user/account/register?returnUrl=" + Uri.EscapeDataString(returnUrl),
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.AccountType"] = AccountTypes.Reader,
                ["Input.Email"] = email,
                ["Input.Password"] = Password,
                ["Input.ConfirmPassword"] = Password,
                ["__RequestVerificationToken"] = HtmlForm.Token(page)
            }));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password)
    {
        var page = await client.GetStringAsync("/user/account/login");
        return await client.PostAsync("/user/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = password,
            ["__RequestVerificationToken"] = HtmlForm.Token(page)
        }));
    }

    private static string ReplaceRid(string path, string rid)
    {
        var uri = new Uri("http://identity.local" + path);
        var query = QueryHelpers.ParseQuery(uri.Query);
        var pairs = query
            .Where(pair => !string.Equals(pair.Key, UserAuthReturnRules.TicketQueryName, StringComparison.OrdinalIgnoreCase))
            .SelectMany(pair => pair.Value.Select(value => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(value ?? string.Empty)}"))
            .ToList();
        pairs.Add($"{UserAuthReturnRules.TicketQueryName}={Uri.EscapeDataString(rid)}");
        return uri.AbsolutePath + "?" + string.Join("&", pairs);
    }

    private static string UniqueEmail(string prefix) =>
        $"{prefix}-{Guid.NewGuid():N}@blogopedia.test";

    private static string ToLocalPath(string url)
    {
        var uri = new Uri(url, UriKind.RelativeOrAbsolute);
        return uri.IsAbsoluteUri ? uri.PathAndQuery : url;
    }
}
