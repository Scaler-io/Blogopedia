using System.Net;
using System.Text.Json;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using IdentityServer.Host.Data;
using IdentityServer.Host.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityServer.Tests.Integration.UserAccounts;

[Collection("identity-server")]
[Trait("Category", "Integration")]
public sealed class UserTenantFlowTests
{
    private const string Password = "Blogopedia-User-1!";
    private readonly IdentityServerFixture _factory;

    public UserTenantFlowTests(IdentityServerFixture factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/user/account/register")]
    [InlineData("/user/account/confirm-email")]
    [InlineData("/user/account/resend-confirmation")]
    [InlineData("/user/account/login")]
    [InlineData("/user/account/forgot-password")]
    [InlineData("/user/account/logout")]
    public async Task UserPages_ReturnOk(string path)
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false });
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("blogopedia.css", html, StringComparison.Ordinal);
        Assert.Contains("Blogopedia", html, StringComparison.Ordinal);
        if (path == "/user/account/register")
        {
            Assert.Contains("data-account-type-tabs", html, StringComparison.Ordinal);
            Assert.Contains("value=\"Author\"", html, StringComparison.Ordinal);
            Assert.Contains("Confirm email", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<ol class=\"bp-stepper\"", html, StringComparison.Ordinal);
            Assert.DoesNotContain("Display name", html, StringComparison.Ordinal);
            Assert.DoesNotContain("Author motivation", html, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task ResetPassword_WithoutToken_RedirectsToForgotPassword()
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false });
        var response = await client.GetAsync("/user/account/reset-password");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/user/account/forgot-password", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task UserWebAuthorize_RedirectsToUserLogin()
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false });
        var (_, challenge) = Pkce.Create();
        var authorize =
            "/connect/authorize?client_id=blogopedia-user-spa" +
            "&redirect_uri=" + Uri.EscapeDataString("http://localhost:4301/auth/callback") +
            "&response_type=code&scope=openid" +
            "&code_challenge=" + challenge +
            "&code_challenge_method=S256";

        var response = await client.GetAsync(authorize);
        Assert.True(
            response.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther,
            $"Expected a login redirect, got {(int)response.StatusCode}");
        var location = response.Headers.Location?.OriginalString ?? string.Empty;
        Assert.Contains("/Account/Login", location, StringComparison.OrdinalIgnoreCase);

        var login = await client.GetAsync(location);
        Assert.True(
            login.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.SeeOther,
            $"Expected a user login redirect, got {(int)login.StatusCode}");
        Assert.Contains("/user/account/login", login.Headers.Location?.OriginalString, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ManagePages_RedirectUnauthenticatedUsersToUserLogin()
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false });
        var response = await client.GetAsync("/user/account/manage");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/user/account/login", response.Headers.Location?.OriginalString, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reader_RegisterConfirmSignIn_Succeeds()
    {
        var email = UniqueEmail("reader");
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        publisher.Clear();

        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAsync(client, email, AccountTypes.Reader);

        var registered = publisher.Messages.OfType<AccountRegistered>().Last(message => message.Email == email);
        Assert.Equal(AccountTypes.Reader, registered.AccountType);
        Assert.Contains(Roles.User, registered.Roles);

        var confirmation = publisher.Messages.OfType<UserEmailConfirmationRequested>().Last(message => message.Email == email);
        var confirmResponse = await client.GetAsync(ToLocalPath(confirmation.ConfirmationUrl));
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);
        var confirmHtml = await confirmResponse.Content.ReadAsStringAsync();
        Assert.Contains("You can sign in now", confirmHtml, StringComparison.Ordinal);

        var loginResponse = await LoginAsync(client, email, Password);
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

        var manageHtml = await client.GetStringAsync("/user/account/manage");
        Assert.Contains(email, manageHtml, StringComparison.Ordinal);
        Assert.Contains(AccountStatuses.Active, manageHtml, StringComparison.Ordinal);
        Assert.Contains(Roles.User, manageHtml, StringComparison.Ordinal);

        await AssertAuthorizationCodeTokenAsync(client);
    }

    [Fact]
    public async Task UnconfirmedLogin_IsRefusedWithoutRevealingStatusOnWrongPassword()
    {
        var email = UniqueEmail("unconfirmed");
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAsync(client, email, AccountTypes.Reader);

        var wrongPassword = await LoginAsync(client, email, "Wrong-Password-1!");
        var wrongHtml = await wrongPassword.Content.ReadAsStringAsync();
        Assert.Contains("Invalid email or password", wrongHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Confirm your email", wrongHtml, StringComparison.Ordinal);

        var refused = await LoginAsync(client, email, Password);
        Assert.Equal(HttpStatusCode.OK, refused.StatusCode);
        var refusedHtml = await refused.Content.ReadAsStringAsync();
        Assert.Contains("Confirm your email before signing in", refusedHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Author_RegisterConfirm_LeavesAccountPendingWithoutApplicationDetails()
    {
        var email = UniqueEmail("author");
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        publisher.Clear();

        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAsync(client, email, AccountTypes.Author);

        using (var scope = _factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<UserUser>>();
            var userDb = scope.ServiceProvider.GetRequiredService<UserIdentityDbContext>();
            var user = await users.FindByEmailAsync(email);
            Assert.NotNull(user);
            Assert.Equal(AccountTypes.Author, user.AccountType);
            Assert.Equal(AccountStatuses.PendingEmailConfirmation, user.AccountStatus);
            Assert.Equal(email.Split('@')[0], user.DisplayName);
            Assert.False(await userDb.AuthorApplications.AnyAsync(row => row.UserId == user.Id));
        }

        var confirmation = publisher.Messages.OfType<UserEmailConfirmationRequested>().Last(message => message.Email == email);
        var confirmHtml = await client.GetStringAsync(ToLocalPath(confirmation.ConfirmationUrl));
        Assert.Contains("awaiting review", confirmHtml, StringComparison.Ordinal);
        Assert.DoesNotContain(publisher.Messages.OfType<AuthorApplicationSubmitted>(), message => message.Email == email);

        var refused = await LoginAsync(client, email, Password);
        var refusedHtml = await refused.Content.ReadAsStringAsync();
        Assert.Contains("awaiting review", refusedHtml, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(AccountStatuses.Rejected, "was not approved")]
    [InlineData(AccountStatuses.Deactivated, "deactivated")]
    public async Task InactiveStatuses_RefuseSignIn(string status, string expectedMessage)
    {
        var email = UniqueEmail(status.ToLowerInvariant());
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        publisher.Clear();

        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAsync(client, email, AccountTypes.Reader);
        var confirmation = publisher.Messages.OfType<UserEmailConfirmationRequested>().Last(message => message.Email == email);
        await client.GetAsync(ToLocalPath(confirmation.ConfirmationUrl));

        using (var scope = _factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<UserUser>>();
            var user = await users.FindByEmailAsync(email);
            Assert.NotNull(user);
            user.AccountStatus = status;
            var updated = await users.UpdateAsync(user);
            Assert.True(updated.Succeeded);
        }

        var refused = await LoginAsync(client, email, Password);
        var refusedHtml = await refused.Content.ReadAsStringAsync();
        Assert.Contains(expectedMessage, refusedHtml, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResendConfirmation_EnforcesCooldown()
    {
        var email = UniqueEmail("resend");
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAsync(client, email, AccountTypes.Reader);

        var resendPage = await client.GetStringAsync("/user/account/resend-confirmation");
        var cooldown = await client.PostAsync("/user/account/resend-confirmation", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["__RequestVerificationToken"] = HtmlForm.Token(resendPage)
        }));
        Assert.Equal(HttpStatusCode.OK, cooldown.StatusCode);
        var cooldownHtml = await cooldown.Content.ReadAsStringAsync();
        Assert.Contains("Wait before requesting another confirmation email", cooldownHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AccountCenter_ChangePassword_AcceptsNewPassword()
    {
        var email = UniqueEmail("password");
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        publisher.Clear();

        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await RegisterAsync(client, email, AccountTypes.Reader);
        var confirmation = publisher.Messages.OfType<UserEmailConfirmationRequested>().Last(message => message.Email == email);
        await client.GetAsync(ToLocalPath(confirmation.ConfirmationUrl));
        var login = await LoginAsync(client, email, Password);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var changePage = await client.GetStringAsync("/user/account/manage/change-password");
        const string nextPassword = "Blogopedia-User-2!";
        var changeResponse = await client.PostAsync("/user/account/manage/change-password", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.CurrentPassword"] = Password,
            ["Input.NewPassword"] = nextPassword,
            ["Input.ConfirmPassword"] = nextPassword,
            ["__RequestVerificationToken"] = HtmlForm.Token(changePage)
        }));
        Assert.Equal(HttpStatusCode.OK, changeResponse.StatusCode);
        var changeHtml = await changeResponse.Content.ReadAsStringAsync();
        Assert.Contains("Password updated", changeHtml, StringComparison.Ordinal);

        using var signedOut = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        var oldLogin = await LoginAsync(signedOut, email, Password);
        var oldHtml = await oldLogin.Content.ReadAsStringAsync();
        Assert.Contains("Invalid email or password", oldHtml, StringComparison.Ordinal);

        var newLogin = await LoginAsync(signedOut, email, nextPassword);
        Assert.Equal(HttpStatusCode.Redirect, newLogin.StatusCode);
    }

    internal static async Task AssertAuthorizationCodeTokenAsync(HttpClient client)
    {
        var (verifier, challenge) = Pkce.Create();
        var authorize =
            "/connect/authorize?client_id=blogopedia-user-spa" +
            "&redirect_uri=" + Uri.EscapeDataString("http://localhost:4301/auth/callback") +
            "&response_type=code" +
            "&scope=" + Uri.EscapeDataString("openid profile email roles permissions blogopedia.api offline_access") +
            "&code_challenge=" + challenge +
            "&code_challenge_method=S256" +
            "&state=user-token-test";

        var authorizeResponse = await client.GetAsync(authorize);
        var location = authorizeResponse.Headers.Location?.OriginalString ?? string.Empty;
        Assert.True(
            authorizeResponse.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Found or HttpStatusCode.SeeOther,
            $"Authorize returned {(int)authorizeResponse.StatusCode} to {location}");
        Assert.Contains("/auth/callback", location, StringComparison.Ordinal);
        var code = QueryHelpers.ParseQuery(new Uri(location).Query)["code"].ToString();
        Assert.False(string.IsNullOrWhiteSpace(code), location);

        using var tokenResponse = await client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = Clients.UserSpa,
            ["code"] = code,
            ["redirect_uri"] = "http://localhost:4301/auth/callback",
            ["code_verifier"] = verifier
        }));
        var json = await tokenResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);
        using var document = JsonDocument.Parse(json);
        Assert.False(string.IsNullOrWhiteSpace(document.RootElement.GetProperty("access_token").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(document.RootElement.GetProperty("id_token").GetString()));
    }

    private async Task RegisterAsync(HttpClient client, string email, string accountType)
    {
        var page = await client.GetStringAsync("/user/account/register");
        var fields = new Dictionary<string, string>
        {
            ["Input.AccountType"] = accountType,
            ["Input.Email"] = email,
            ["Input.Password"] = Password,
            ["Input.ConfirmPassword"] = Password,
            ["__RequestVerificationToken"] = HtmlForm.Token(page)
        };

        var response = await client.PostAsync("/user/account/register", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Check your email to confirm the account", html, StringComparison.Ordinal);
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

    private static string UniqueEmail(string prefix) =>
        $"{prefix}-{Guid.NewGuid():N}@blogopedia.test";

    private static string ToLocalPath(string url)
    {
        var uri = new Uri(url, UriKind.RelativeOrAbsolute);
        return uri.IsAbsoluteUri ? uri.PathAndQuery : url;
    }
}
