using System.Net;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityServer.Tests;

[Collection("identity-server")]
public sealed class AdminAccountCenterTests
{
    private readonly IdentityServerFixture _factory;

    private string DefaultManagerPassword => _factory.SeedOptions.ContentManager.Password;

    public AdminAccountCenterTests(IdentityServerFixture factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/admin/account/manage")]
    [InlineData("/admin/account/manage/change-password")]
    [InlineData("/admin/account/manage/phone")]
    [InlineData("/admin/account/manage/two-factor")]
    public async Task ManagePages_RedirectUnauthenticatedUsersToAdminLogin(string path)
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false });

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/admin/account/login", response.Headers.Location?.OriginalString, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ManagePages_ForbidAuthenticatedNonAdminTenantUser()
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        var loginPage = await client.GetStringAsync("/Account/Login");
        var loginResponse = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "alice",
            ["Input.Password"] = "alice",
            ["Input.Button"] = "login",
            ["__RequestVerificationToken"] = HtmlForm.Token(loginPage)
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

        var manageResponse = await client.GetAsync("/admin/account/manage");
        Assert.True(
            manageResponse.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,
            $"Expected Forbidden or AccessDenied redirect, got {(int)manageResponse.StatusCode}");
        if (manageResponse.StatusCode == HttpStatusCode.Redirect)
        {
            Assert.Contains("/Account/AccessDenied", manageResponse.Headers.Location?.OriginalString, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Overview_NavLink_AndTokenlessResetPasswordRedirect_WorkForSignedInAdmin()
    {
        await ResetManagerAccountAsync();
        using var client = await CreateSignedInManagerClientAsync();

        var homeHtml = await client.GetStringAsync("/");
        Assert.Contains("/admin/account/manage", homeHtml, StringComparison.Ordinal);
        Assert.Contains("Account center", homeHtml, StringComparison.Ordinal);

        var manageHtml = await client.GetStringAsync("/admin/account/manage");
        Assert.Contains("Account center", manageHtml, StringComparison.Ordinal);
        Assert.Contains("manager@blogopedia.dev", manageHtml, StringComparison.Ordinal);
        Assert.Contains("Enabled · Email", manageHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("Check the form", manageHtml, StringComparison.Ordinal);

        var resetRedirect = await client.GetAsync("/admin/account/reset-password");
        Assert.Equal(HttpStatusCode.Redirect, resetRedirect.StatusCode);
        Assert.Equal("/admin/account/manage/change-password", resetRedirect.Headers.Location?.OriginalString);

        using var anonClient = _factory.CreateClient(new() { AllowAutoRedirect = false });
        var anonRedirect = await anonClient.GetAsync("/admin/account/reset-password");
        Assert.Equal(HttpStatusCode.Redirect, anonRedirect.StatusCode);
        Assert.Contains("/admin/account/forgot-password", anonRedirect.Headers.Location?.OriginalString, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ChangePassword_WithCurrentPassword_RotatesStampReSignsSessionAndPublishesNotice()
    {
        await ResetManagerAccountAsync();
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        using var client = await CreateSignedInManagerClientAsync();
        publisher.Clear();

        var stampBefore = await GetSecurityStampAsync("manager");
        var page = await client.GetStringAsync("/admin/account/manage/change-password");

        using var wrongAjax = CreateAjaxPost(
            "/admin/account/manage/change-password?handler=CurrentPassword",
            new Dictionary<string, string>
            {
                ["CurrentInput.CurrentPassword"] = "Wrong-Pass-1!",
                ["CurrentInput.NewPassword"] = "Blogopedia-Manager-9!",
                ["CurrentInput.ConfirmPassword"] = "Blogopedia-Manager-9!",
                ["__RequestVerificationToken"] = HtmlForm.Token(page)
            });
        using var wrongResponse = await client.SendAsync(wrongAjax);
        var wrongJson = await wrongResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, wrongResponse.StatusCode);
        Assert.Contains("CurrentInput.CurrentPassword", wrongJson, StringComparison.Ordinal);
        Assert.Contains("Current password is incorrect.", wrongJson, StringComparison.Ordinal);

        try
        {
            page = await client.GetStringAsync("/admin/account/manage/change-password");
            using var validAjax = CreateAjaxPost(
                "/admin/account/manage/change-password?handler=CurrentPassword",
                new Dictionary<string, string>
                {
                    ["CurrentInput.CurrentPassword"] = DefaultManagerPassword,
                    ["CurrentInput.NewPassword"] = "Blogopedia-Manager-9!",
                    ["CurrentInput.ConfirmPassword"] = "Blogopedia-Manager-9!",
                    ["__RequestVerificationToken"] = HtmlForm.Token(page)
                });
            using var validResponse = await client.SendAsync(validAjax);
            var validJson = await validResponse.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, validResponse.StatusCode);
            Assert.Contains("Password updated", validJson, StringComparison.Ordinal);

            var stampAfter = await GetSecurityStampAsync("manager");
            Assert.NotEqual(stampBefore, stampAfter);
            Assert.Contains(
                publisher.Messages,
                msg => msg is AdminAccountSecurityChanged changed
                       && changed.Change == AdminSecurityChanges.PasswordChanged
                       && changed.Email == "manager@blogopedia.dev");

            var manageAfter = await client.GetAsync("/admin/account/manage");
            Assert.Equal(HttpStatusCode.OK, manageAfter.StatusCode);
        }
        finally
        {
            await ResetManagerAccountAsync();
        }
    }

    [Fact]
    public async Task ChangePassword_WithEmailCode_EnforcesCooldownRejectsCrossPurposeAndUpdatesPassword()
    {
        await ResetManagerAccountAsync();
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        using var client = await CreateSignedInManagerClientAsync();
        publisher.Clear();

        try
        {
            var page = await client.GetStringAsync("/admin/account/manage/change-password?method=code");

            using var unverifiedSmsReq = CreateAjaxPost(
                "/admin/account/manage/change-password?handler=SendCode",
                new Dictionary<string, string>
                {
                    ["CodeInput.Channel"] = AdminSecurityChannels.Sms,
                    ["__RequestVerificationToken"] = HtmlForm.Token(page)
                });
            using var unverifiedSmsRes = await client.SendAsync(unverifiedSmsReq);
            Assert.Equal(HttpStatusCode.BadRequest, unverifiedSmsRes.StatusCode);

            page = await client.GetStringAsync("/admin/account/manage/change-password?method=code");
            using var sendReq = CreateAjaxPost(
                "/admin/account/manage/change-password?handler=SendCode",
                new Dictionary<string, string>
                {
                    ["CodeInput.Channel"] = AdminSecurityChannels.Email,
                    ["__RequestVerificationToken"] = HtmlForm.Token(page)
                });
            using var sendRes = await client.SendAsync(sendReq);
            var sendJson = await sendRes.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, sendRes.StatusCode);
            Assert.Contains("m***@blogopedia.dev", sendJson, StringComparison.Ordinal);
            Assert.Contains(
                publisher.Messages,
                msg => msg is AdminSecurityCodeIssued issued
                       && issued.Purpose == AdminSecurityPurposes.PasswordChange
                       && issued.Channel == AdminSecurityChannels.Email);

            var passwordCode = await CurrentCodeAsync("manager", AdminSecurityPurposes.PasswordChange);

            page = await client.GetStringAsync("/admin/account/manage/change-password?method=code");
            using var cooldownReq = CreateAjaxPost(
                "/admin/account/manage/change-password?handler=SendCode",
                new Dictionary<string, string>
                {
                    ["CodeInput.Channel"] = AdminSecurityChannels.Email,
                    ["__RequestVerificationToken"] = HtmlForm.Token(page)
                });
            using var cooldownRes = await client.SendAsync(cooldownReq);
            Assert.Equal(HttpStatusCode.BadRequest, cooldownRes.StatusCode);

            var phonePage = await client.GetStringAsync("/admin/account/manage/phone");
            using var phoneSendReq = CreateAjaxPost(
                "/admin/account/manage/phone?handler=SendCode",
                new Dictionary<string, string>
                {
                    ["SendInput.PhoneNumber"] = "+61412345678",
                    ["__RequestVerificationToken"] = HtmlForm.Token(phonePage)
                });
            using var phoneSendRes = await client.SendAsync(phoneSendReq);
            Assert.Equal(HttpStatusCode.OK, phoneSendRes.StatusCode);
            var phoneCode = await CurrentCodeAsync("manager", AdminSecurityPurposes.PhoneVerify);

            page = await client.GetStringAsync("/admin/account/manage/change-password?method=code");
            using var crossPurposeReq = CreateAjaxPost(
                "/admin/account/manage/change-password?handler=VerifyCode",
                new Dictionary<string, string>
                {
                    ["CodeInput.Channel"] = AdminSecurityChannels.Email,
                    ["CodeInput.Code"] = phoneCode,
                    ["CodeInput.NewPassword"] = "Blogopedia-Manager-8!",
                    ["CodeInput.ConfirmPassword"] = "Blogopedia-Manager-8!",
                    ["__RequestVerificationToken"] = HtmlForm.Token(page)
                });
            using var crossPurposeRes = await client.SendAsync(crossPurposeReq);
            Assert.Equal(HttpStatusCode.BadRequest, crossPurposeRes.StatusCode);

            page = await client.GetStringAsync("/admin/account/manage/change-password?method=code");
            using var verifyReq = CreateAjaxPost(
                "/admin/account/manage/change-password?handler=VerifyCode",
                new Dictionary<string, string>
                {
                    ["CodeInput.Channel"] = AdminSecurityChannels.Email,
                    ["CodeInput.Code"] = passwordCode,
                    ["CodeInput.NewPassword"] = "Blogopedia-Manager-8!",
                    ["CodeInput.ConfirmPassword"] = "Blogopedia-Manager-8!",
                    ["__RequestVerificationToken"] = HtmlForm.Token(page)
                });
            using var verifyRes = await client.SendAsync(verifyReq);
            var verifyJson = await verifyRes.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, verifyRes.StatusCode);
            Assert.Contains("Password updated", verifyJson, StringComparison.Ordinal);

            using var scope = _factory.Services.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
            var manager = await users.FindByNameAsync("manager");
            Assert.NotNull(manager);
            Assert.True(await users.CheckPasswordAsync(manager, "Blogopedia-Manager-8!"));
            Assert.NotNull(manager.PasswordChangedAt);
        }
        finally
        {
            await ResetManagerAccountAsync();
        }
    }

    [Fact]
    public async Task PhoneVerification_KeepsPreviousVerifiedPhoneUntilNewPhoneIsConfirmed()
    {
        await ResetManagerAccountAsync();
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        using var client = await CreateSignedInManagerClientAsync();
        publisher.Clear();

        try
        {
            var phonePage = await client.GetStringAsync("/admin/account/manage/phone");
            using var badPhoneReq = CreateAjaxPost(
                "/admin/account/manage/phone?handler=SendCode",
                new Dictionary<string, string>
                {
                    ["SendInput.PhoneNumber"] = "0412345678",
                    ["__RequestVerificationToken"] = HtmlForm.Token(phonePage)
                });
            using var badPhoneRes = await client.SendAsync(badPhoneReq);
            Assert.Equal(HttpStatusCode.BadRequest, badPhoneRes.StatusCode);

            phonePage = await client.GetStringAsync("/admin/account/manage/phone");
            using var sendFirstReq = CreateAjaxPost(
                "/admin/account/manage/phone?handler=SendCode",
                new Dictionary<string, string>
                {
                    ["SendInput.PhoneNumber"] = "+61412345234",
                    ["__RequestVerificationToken"] = HtmlForm.Token(phonePage)
                });
            using var sendFirstRes = await client.SendAsync(sendFirstReq);
            Assert.Equal(HttpStatusCode.OK, sendFirstRes.StatusCode);
            Assert.Contains(
                publisher.Messages,
                msg => msg is AdminSecurityCodeIssued issued
                       && issued.Purpose == AdminSecurityPurposes.PhoneVerify
                       && issued.Channel == AdminSecurityChannels.Sms
                       && issued.PhoneNumber == "+61412345234");

            var firstCode = await CurrentCodeAsync("manager", AdminSecurityPurposes.PhoneVerify);
            phonePage = await client.GetStringAsync("/admin/account/manage/phone");
            using var verifyFirstReq = CreateAjaxPost(
                "/admin/account/manage/phone?handler=Verify",
                new Dictionary<string, string>
                {
                    ["VerifyInput.Code"] = firstCode,
                    ["__RequestVerificationToken"] = HtmlForm.Token(phonePage)
                });
            using var verifyFirstRes = await client.SendAsync(verifyFirstReq);
            Assert.Equal(HttpStatusCode.OK, verifyFirstRes.StatusCode);

            await AllowResendAsync("manager", AdminSecurityPurposes.PhoneVerify);
            phonePage = await client.GetStringAsync("/admin/account/manage/phone");
            using var sendSecondReq = CreateAjaxPost(
                "/admin/account/manage/phone?handler=SendCode",
                new Dictionary<string, string>
                {
                    ["SendInput.PhoneNumber"] = "+61498765999",
                    ["__RequestVerificationToken"] = HtmlForm.Token(phonePage)
                });
            using var sendSecondRes = await client.SendAsync(sendSecondReq);
            Assert.Equal(HttpStatusCode.OK, sendSecondRes.StatusCode);

            using (var checkScope = _factory.Services.CreateScope())
            {
                var users = checkScope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
                var manager = await users.FindByNameAsync("manager");
                Assert.NotNull(manager);
                Assert.Equal("+61412345234", manager.PhoneNumber);
                Assert.True(manager.PhoneNumberConfirmed);
            }

            var secondCode = await CurrentCodeAsync("manager", AdminSecurityPurposes.PhoneVerify);
            phonePage = await client.GetStringAsync("/admin/account/manage/phone");
            using var verifySecondReq = CreateAjaxPost(
                "/admin/account/manage/phone?handler=Verify",
                new Dictionary<string, string>
                {
                    ["VerifyInput.Code"] = secondCode,
                    ["__RequestVerificationToken"] = HtmlForm.Token(phonePage)
                });
            using var verifySecondRes = await client.SendAsync(verifySecondReq);
            Assert.Equal(HttpStatusCode.OK, verifySecondRes.StatusCode);

            using (var finalScope = _factory.Services.CreateScope())
            {
                var users = finalScope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
                var manager = await users.FindByNameAsync("manager");
                Assert.NotNull(manager);
                Assert.Equal("+61498765999", manager.PhoneNumber);
                Assert.True(manager.PhoneNumberConfirmed);
            }
        }
        finally
        {
            await ResetManagerAccountAsync();
        }
    }

    [Fact]
    public async Task TwoFactor_SwitchToSms_DisableAllowsDirectLogin_AndReEnableRestoresChallenge()
    {
        await ResetManagerAccountAsync();
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        using var client = await CreateSignedInManagerClientAsync();

        try
        {
            await SetVerifiedPhoneAsync("manager", "+61412345234");
            publisher.Clear();

            var twoFactorPage = await client.GetStringAsync("/admin/account/manage/two-factor");
            using var sendSwitchReq = CreateAjaxPost(
                "/admin/account/manage/two-factor?handler=SendSwitchCode",
                new Dictionary<string, string>
                {
                    ["SwitchInput.Channel"] = AdminSecurityChannels.Sms,
                    ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
                });
            using var sendSwitchRes = await client.SendAsync(sendSwitchReq);
            Assert.Equal(HttpStatusCode.OK, sendSwitchRes.StatusCode);

            var switchCode = await CurrentCodeAsync("manager", AdminSecurityPurposes.TwoFactorToggle);
            twoFactorPage = await client.GetStringAsync("/admin/account/manage/two-factor");
            using var switchReq = CreateAjaxPost(
                "/admin/account/manage/two-factor?handler=SwitchChannel",
                new Dictionary<string, string>
                {
                    ["SwitchInput.Channel"] = AdminSecurityChannels.Sms,
                    ["SwitchInput.Code"] = switchCode,
                    ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
                });
            using var switchRes = await client.SendAsync(switchReq);
            Assert.Equal(HttpStatusCode.OK, switchRes.StatusCode);
            Assert.Contains(
                publisher.Messages,
                msg => msg is AdminAccountSecurityChanged changed
                       && changed.Change == AdminSecurityChanges.TwoFactorChannelChanged);

            using (var smsLoginClient = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true }))
            {
                publisher.Clear();
                var loginHtml = await smsLoginClient.GetStringAsync("/admin/account/login");
                var loginRes = await smsLoginClient.PostAsync("/admin/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["Input.Username"] = "manager",
                    ["Input.Password"] = DefaultManagerPassword,
                    ["__RequestVerificationToken"] = HtmlForm.Token(loginHtml)
                }));
                Assert.Equal(HttpStatusCode.Redirect, loginRes.StatusCode);
                Assert.Contains("/admin/account/login-with-2fa", loginRes.Headers.Location?.OriginalString, StringComparison.Ordinal);
                Assert.Contains(
                    publisher.Messages,
                    msg => msg is AdminSecurityCodeIssued issued
                           && issued.Purpose == AdminSecurityPurposes.Login
                           && issued.Channel == AdminSecurityChannels.Sms
                           && issued.PhoneNumber == "+61412345234");

                var challengeHtml = WebUtility.HtmlDecode(await smsLoginClient.GetStringAsync(loginRes.Headers.Location));
                Assert.Contains("+61 *** *** 234", challengeHtml, StringComparison.Ordinal);
            }

            await AllowResendAsync("manager", AdminSecurityPurposes.TwoFactorToggle);
            twoFactorPage = await client.GetStringAsync("/admin/account/manage/two-factor?tab=disable");
            using var sendDisableReq = CreateAjaxPost(
                "/admin/account/manage/two-factor?handler=SendDisableCode",
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
                });
            using var sendDisableRes = await client.SendAsync(sendDisableReq);
            Assert.Equal(HttpStatusCode.OK, sendDisableRes.StatusCode);

            var disableCode = await CurrentCodeAsync("manager", AdminSecurityPurposes.TwoFactorToggle);
            twoFactorPage = await client.GetStringAsync("/admin/account/manage/two-factor?tab=disable");
            using var wrongPasswordDisableReq = CreateAjaxPost(
                "/admin/account/manage/two-factor?handler=Disable",
                new Dictionary<string, string>
                {
                    ["DisableInput.CurrentPassword"] = "Wrong-Password-1!",
                    ["DisableInput.Code"] = disableCode,
                    ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
                });
            using var wrongPasswordDisableRes = await client.SendAsync(wrongPasswordDisableReq);
            Assert.Equal(HttpStatusCode.BadRequest, wrongPasswordDisableRes.StatusCode);

            twoFactorPage = await client.GetStringAsync("/admin/account/manage/two-factor?tab=disable");
            using var disableReq = CreateAjaxPost(
                "/admin/account/manage/two-factor?handler=Disable",
                new Dictionary<string, string>
                {
                    ["DisableInput.CurrentPassword"] = DefaultManagerPassword,
                    ["DisableInput.Code"] = disableCode,
                    ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
                });
            using var disableRes = await client.SendAsync(disableReq);
            Assert.Equal(HttpStatusCode.OK, disableRes.StatusCode);

            using (var directLoginClient = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true }))
            {
                var loginHtml = await directLoginClient.GetStringAsync("/admin/account/login");
                var directRes = await directLoginClient.PostAsync("/admin/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["Input.Username"] = "manager",
                    ["Input.Password"] = DefaultManagerPassword,
                    ["__RequestVerificationToken"] = HtmlForm.Token(loginHtml)
                }));
                Assert.Equal(HttpStatusCode.Redirect, directRes.StatusCode);
                Assert.DoesNotContain("login-with-2fa", directRes.Headers.Location?.OriginalString ?? string.Empty, StringComparison.Ordinal);

                var manageRes = await directLoginClient.GetAsync("/admin/account/manage");
                Assert.Equal(HttpStatusCode.OK, manageRes.StatusCode);
            }

            await AllowResendAsync("manager", AdminSecurityPurposes.TwoFactorToggle);
            twoFactorPage = await client.GetStringAsync("/admin/account/manage/two-factor");
            using var sendEnableReq = CreateAjaxPost(
                "/admin/account/manage/two-factor?handler=SendEnableCode",
                new Dictionary<string, string>
                {
                    ["EnableInput.Channel"] = AdminSecurityChannels.Email,
                    ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
                });
            using var sendEnableRes = await client.SendAsync(sendEnableReq);
            Assert.Equal(HttpStatusCode.OK, sendEnableRes.StatusCode);

            var enableCode = await CurrentCodeAsync("manager", AdminSecurityPurposes.TwoFactorToggle);
            twoFactorPage = await client.GetStringAsync("/admin/account/manage/two-factor");
            using var enableReq = CreateAjaxPost(
                "/admin/account/manage/two-factor?handler=Enable",
                new Dictionary<string, string>
                {
                    ["EnableInput.Channel"] = AdminSecurityChannels.Email,
                    ["EnableInput.Code"] = enableCode,
                    ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
                });
            using var enableRes = await client.SendAsync(enableReq);
            Assert.Equal(HttpStatusCode.OK, enableRes.StatusCode);
        }
        finally
        {
            await ResetManagerAccountAsync();
        }
    }

    [Fact]
    public async Task SecurityCode_InvalidatesAfterFiveFailedAttempts()
    {
        await ResetManagerAccountAsync();
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var securityCodes = scope.ServiceProvider.GetRequiredService<AdminSecurityCodeService>();
        var manager = await users.FindByNameAsync("manager");
        Assert.NotNull(manager);

        var issued = await securityCodes.IssueAsync(
            manager,
            AdminSecurityPurposes.PasswordChange,
            AdminSecurityChannels.Email);
        Assert.True(issued.Succeeded);
        var validCode = await CurrentCodeAsync("manager", AdminSecurityPurposes.PasswordChange);
        var wrongCode = validCode == "000000" ? "999999" : "000000";

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var wrongResult = await securityCodes.VerifyAsync(
                manager,
                AdminSecurityPurposes.PasswordChange,
                wrongCode);
            Assert.False(wrongResult.IsValid);
        }

        var sixthAttemptWithOriginalValidCode = await securityCodes.VerifyAsync(
            manager,
            AdminSecurityPurposes.PasswordChange,
            validCode);
        Assert.False(sixthAttemptWithOriginalValidCode.IsValid);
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

    private async Task AllowResendAsync(string userName, string purpose)
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var user = await users.FindByNameAsync(userName);
        Assert.NotNull(user);
        var issuedAt = DateTimeOffset.UtcNow.AddMinutes(-2).ToUnixTimeSeconds().ToString();
        await users.SetAuthenticationTokenAsync(
            user,
            AdminSecurityCodeService.TokenProvider,
            AdminSecurityCodeService.IssuedAtTokenName(purpose),
            issuedAt);
    }

    private async Task SetVerifiedPhoneAsync(string userName, string phoneNumber)
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var user = await users.FindByNameAsync(userName);
        Assert.NotNull(user);
        user.PhoneNumber = phoneNumber;
        user.PhoneNumberConfirmed = true;
        await users.UpdateAsync(user);
    }

    private async Task<string?> GetSecurityStampAsync(string userName)
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var user = await users.FindByNameAsync(userName);
        Assert.NotNull(user);
        return user.SecurityStamp;
    }

    private async Task ResetManagerAccountAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var securityCodes = scope.ServiceProvider.GetRequiredService<AdminSecurityCodeService>();
        var user = await users.FindByNameAsync("manager");
        Assert.NotNull(user);

        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);
        user.TwoFactorEnabled = true;
        user.TwoFactorChannel = AdminSecurityChannels.Email;
        user.PhoneNumber = null;
        user.PhoneNumberConfirmed = false;
        await users.UpdateAsync(user);

        foreach (var purpose in new[]
                 {
                     AdminSecurityPurposes.Login,
                     AdminSecurityPurposes.PasswordChange,
                     AdminSecurityPurposes.PhoneVerify,
                     AdminSecurityPurposes.TwoFactorToggle
                 })
        {
            await users.RemoveAuthenticationTokenAsync(user, AdminSecurityCodeService.TokenProvider, AdminSecurityCodeService.CodeTokenName(purpose));
            await users.RemoveAuthenticationTokenAsync(user, AdminSecurityCodeService.TokenProvider, AdminSecurityCodeService.IssuedAtTokenName(purpose));
            await users.RemoveAuthenticationTokenAsync(user, AdminSecurityCodeService.TokenProvider, AdminSecurityCodeService.AttemptsTokenName(purpose));
        }

        await securityCodes.ClearPendingPhoneAsync(user);

        if (!await users.CheckPasswordAsync(user, DefaultManagerPassword))
        {
            var restored = await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), DefaultManagerPassword);
            Assert.True(restored.Succeeded, string.Join(", ", restored.Errors.Select(error => error.Description)));
        }
    }
}
