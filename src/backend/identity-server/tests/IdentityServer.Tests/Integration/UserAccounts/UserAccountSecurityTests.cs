using System.Net;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityServer.Tests.Integration.UserAccounts;

[Collection("identity-server")]
[Trait("Category", "Integration")]
public sealed class UserAccountSecurityTests
{
    private const string Password = "Blogopedia-User-1!";
    private readonly IdentityServerFixture _factory;

    public UserAccountSecurityTests(IdentityServerFixture factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/user/account/manage/phone")]
    [InlineData("/user/account/manage/two-factor")]
    public async Task SecurityPages_RedirectUnauthenticatedUsersToUserLogin(string path)
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false });
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/user/account/login", response.Headers.Location?.OriginalString, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoginWith2fa_WithoutChallenge_RedirectsToLogin()
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false });
        var response = await client.GetAsync("/user/account/login-with-2fa");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/user/account/login", response.Headers.Location?.OriginalString, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Overview_ShowsOptionalTwoFactorDisabledByDefault()
    {
        var email = UniqueEmail("overview");
        using var client = await RegisterConfirmAndSignInAsync(email);

        var manageHtml = await client.GetStringAsync("/user/account/manage");
        Assert.Contains("Two-factor verification", manageHtml, StringComparison.Ordinal);
        Assert.Contains("Disabled", manageHtml, StringComparison.Ordinal);
        Assert.Contains("/user/account/manage/phone", manageHtml, StringComparison.Ordinal);
        Assert.Contains("/user/account/manage/two-factor", manageHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_WithTwoFactorEnabled_RequiresCodeThenSignsIn()
    {
        var email = UniqueEmail("twofa");
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        using var client = await RegisterConfirmAndSignInAsync(email);
        await EnableEmailTwoFactorAsync(email);
        await SignOutAsync(client);

        publisher.Clear();
        using var loginClient = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        var loginPage = await loginClient.GetStringAsync("/user/account/login");
        var loginResponse = await loginClient.PostAsync("/user/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = Password,
            ["__RequestVerificationToken"] = HtmlForm.Token(loginPage)
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        Assert.Contains("/user/account/login-with-2fa", loginResponse.Headers.Location?.OriginalString, StringComparison.Ordinal);
        Assert.Contains(publisher.Messages, message => message is UserTwoFactorCodeIssued issued && issued.Email == email);

        var twoFactorPage = await loginClient.GetStringAsync(loginResponse.Headers.Location);
        var code = await CurrentUserCodeAsync(email, AdminSecurityPurposes.Login);
        var blockedResend = await loginClient.PostAsync("/user/account/login-with-2fa?handler=Resend", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
        }));
        Assert.Equal(HttpStatusCode.OK, blockedResend.StatusCode);
        Assert.Contains("You can resend the code in", await blockedResend.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        twoFactorPage = await loginClient.GetStringAsync("/user/account/login-with-2fa");
        var verifyResponse = await loginClient.PostAsync("/user/account/login-with-2fa", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Code"] = code,
            ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
        }));
        Assert.Equal(HttpStatusCode.Redirect, verifyResponse.StatusCode);

        var manage = await loginClient.GetAsync("/user/account/manage");
        Assert.Equal(HttpStatusCode.OK, manage.StatusCode);
        Assert.Contains("Enabled · Email", await manage.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        await UserTenantFlowTests.AssertAuthorizationCodeTokenAsync(loginClient);
    }

    [Fact]
    public async Task PhoneVerification_AndTwoFactorEnable_PublishUserSecurityEvents()
    {
        var email = UniqueEmail("security");
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        using var client = await RegisterConfirmAndSignInAsync(email);
        publisher.Clear();

        var phonePage = await client.GetStringAsync("/user/account/manage/phone");
        using var sendPhone = CreateAjaxPost(
            "/user/account/manage/phone?handler=SendCode",
            new Dictionary<string, string>
            {
                ["SendInput.PhoneNumber"] = "+61412345678",
                ["__RequestVerificationToken"] = HtmlForm.Token(phonePage)
            });
        using var sendPhoneResponse = await client.SendAsync(sendPhone);
        Assert.Equal(HttpStatusCode.OK, sendPhoneResponse.StatusCode);
        Assert.Contains(
            publisher.Messages,
            message => message is UserSecurityCodeIssued issued
                       && issued.Purpose == AdminSecurityPurposes.PhoneVerify
                       && issued.Channel == AdminSecurityChannels.Sms);

        var phoneCode = await CurrentUserCodeAsync(email, AdminSecurityPurposes.PhoneVerify);
        phonePage = await client.GetStringAsync("/user/account/manage/phone");
        using var verifyPhone = CreateAjaxPost(
            "/user/account/manage/phone?handler=Verify",
            new Dictionary<string, string>
            {
                ["VerifyInput.Code"] = phoneCode,
                ["__RequestVerificationToken"] = HtmlForm.Token(phonePage)
            });
        using var verifyPhoneResponse = await client.SendAsync(verifyPhone);
        Assert.Equal(HttpStatusCode.OK, verifyPhoneResponse.StatusCode);
        Assert.Contains(
            publisher.Messages,
            message => message is UserAccountSecurityChanged changed
                       && changed.Change == AdminSecurityChanges.PhoneVerified);

        var twoFactorPage = await client.GetStringAsync("/user/account/manage/two-factor");
        using var sendEnable = CreateAjaxPost(
            "/user/account/manage/two-factor?handler=SendEnableCode",
            new Dictionary<string, string>
            {
                ["EnableInput.Channel"] = AdminSecurityChannels.Email,
                ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
            });
        using var sendEnableResponse = await client.SendAsync(sendEnable);
        Assert.Equal(HttpStatusCode.OK, sendEnableResponse.StatusCode);

        var enableCode = await CurrentUserCodeAsync(email, AdminSecurityPurposes.TwoFactorToggle);
        twoFactorPage = await client.GetStringAsync("/user/account/manage/two-factor");
        using var enable = CreateAjaxPost(
            "/user/account/manage/two-factor?handler=Enable",
            new Dictionary<string, string>
            {
                ["EnableInput.Channel"] = AdminSecurityChannels.Email,
                ["EnableInput.Code"] = enableCode,
                ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
            });
        using var enableResponse = await client.SendAsync(enable);
        Assert.Equal(HttpStatusCode.OK, enableResponse.StatusCode);
        Assert.Contains("Two-factor verification enabled", await enableResponse.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Contains(
            publisher.Messages,
            message => message is UserAccountSecurityChanged changed
                       && changed.Change == AdminSecurityChanges.TwoFactorEnabled);
    }

    private async Task<HttpClient> RegisterConfirmAndSignInAsync(string email)
    {
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        publisher.Clear();
        var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        var page = await client.GetStringAsync("/user/account/register");
        var register = await client.PostAsync("/user/account/register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.AccountType"] = AccountTypes.Reader,
            ["Input.Email"] = email,
            ["Input.Password"] = Password,
            ["Input.ConfirmPassword"] = Password,
            ["__RequestVerificationToken"] = HtmlForm.Token(page)
        }));
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var confirmation = publisher.Messages.OfType<UserEmailConfirmationRequested>().Last(message => message.Email == email);
        var confirmPath = new Uri(confirmation.ConfirmationUrl, UriKind.RelativeOrAbsolute);
        await client.GetAsync(confirmPath.IsAbsoluteUri ? confirmPath.PathAndQuery : confirmation.ConfirmationUrl);

        var loginPage = await client.GetStringAsync("/user/account/login");
        var login = await client.PostAsync("/user/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = Password,
            ["__RequestVerificationToken"] = HtmlForm.Token(loginPage)
        }));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return client;
    }

    private async Task EnableEmailTwoFactorAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<UserUser>>();
        var user = await users.FindByEmailAsync(email);
        Assert.NotNull(user);
        user.TwoFactorEnabled = true;
        user.TwoFactorChannel = AdminSecurityChannels.Email;
        var updated = await users.UpdateAsync(user);
        Assert.True(updated.Succeeded);
    }

    private static async Task SignOutAsync(HttpClient client)
    {
        var logoutPage = await client.GetStringAsync("/user/account/logout");
        var logout = await client.PostAsync("/user/account/logout", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = HtmlForm.Token(logoutPage)
        }));
        Assert.True(logout.IsSuccessStatusCode || logout.StatusCode == HttpStatusCode.Redirect);
    }

    private async Task<string> CurrentUserCodeAsync(string email, string purpose)
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<UserUser>>();
        var inbox = scope.ServiceProvider.GetRequiredService<UserTwoFactorCodeInbox>();
        var user = await users.FindByEmailAsync(email);
        Assert.NotNull(user);
        Assert.True(inbox.TryGet(user.Id, purpose, out var code));
        Assert.Matches("^[0-9]{6}$", code);
        return code;
    }

    private static HttpRequestMessage CreateAjaxPost(string url, IDictionary<string, string> formFields)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new FormUrlEncodedContent(formFields)
        };
        request.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");
        request.Headers.Accept.ParseAdd("application/json");
        return request;
    }

    private static string UniqueEmail(string prefix) =>
        $"{prefix}-{Guid.NewGuid():N}@blogopedia.test";
}
