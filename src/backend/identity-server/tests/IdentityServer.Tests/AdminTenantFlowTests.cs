using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Blogopedia.Contracts.Constants;
using IdentityServer.Host.Data;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Seed;
using Blogopedia.Contracts.Events;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityServer.Tests;

[Collection("identity-server")]
public sealed class AdminTenantFlowTests
{
    private readonly IdentityServerFixture _factory;

    public AdminTenantFlowTests(IdentityServerFixture factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Seeder_IsIdempotent()
    {
        using var scope = _factory.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();
        var first = await seeder.SeedAsync();
        var second = await seeder.SeedAsync();

        Assert.Equal(0, second.ResourceChanges);
        Assert.Equal(0, second.RoleChanges);
        Assert.Equal(0, second.AccountChanges);
        Assert.True(first.ResourceChanges >= 0);
    }

    [Fact]
    public async Task Seeder_DoesNotOverrideExistingData()
    {
        using var scope = _factory.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var adminDb = scope.ServiceProvider.GetRequiredService<AdminIdentityDbContext>();

        await seeder.SeedAsync();

        var admin = await users.FindByNameAsync("admin");
        Assert.NotNull(admin);
        var originalDisplayName = admin.DisplayName;
        admin.DisplayName = "Changed Admin Name";
        var updated = await users.UpdateAsync(admin);
        Assert.True(updated.Succeeded, string.Join(", ", updated.Errors.Select(error => error.Description)));

        var adminRole = await adminDb.Roles.SingleAsync(role => role.Name == Roles.Admin);
        var auditPermission = await adminDb.Permissions.SingleAsync(permission => permission.Name == Permissions.Admin.AuditRead);
        var existingMap = await adminDb.RolePermissions.SingleAsync(
            map => map.RoleId == adminRole.Id && map.PermissionId == auditPermission.Id);
        adminDb.RolePermissions.Remove(existingMap);
        await adminDb.SaveChangesAsync();

        try
        {
            var result = await seeder.SeedAsync();
            Assert.Equal(0, result.ResourceChanges);
            Assert.Equal(0, result.RoleChanges);
            Assert.Equal(0, result.AccountChanges);

            var unchanged = await users.FindByNameAsync("admin");
            Assert.NotNull(unchanged);
            Assert.Equal("Changed Admin Name", unchanged.DisplayName);
            Assert.False(await adminDb.RolePermissions.AnyAsync(
                map => map.RoleId == adminRole.Id && map.PermissionId == auditPermission.Id));
        }
        finally
        {
            var restoreUser = await users.FindByNameAsync("admin");
            Assert.NotNull(restoreUser);
            restoreUser.DisplayName = originalDisplayName;
            var restored = await users.UpdateAsync(restoreUser);
            Assert.True(restored.Succeeded, string.Join(", ", restored.Errors.Select(error => error.Description)));

            if (!await adminDb.RolePermissions.AnyAsync(
                    map => map.RoleId == adminRole.Id && map.PermissionId == auditPermission.Id))
            {
                adminDb.RolePermissions.Add(new RolePermission
                {
                    RoleId = adminRole.Id,
                    PermissionId = auditPermission.Id
                });
                await adminDb.SaveChangesAsync();
            }
        }
    }

    [Fact]
    public async Task ClientCredentials_IssuesMachineToken()
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = Clients.Content,
            ["client_secret"] = "blogopedia-local-content-secret",
            ["scope"] = Scopes.ContentInternal
        }));

        var json = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(json);
        Assert.False(string.IsNullOrWhiteSpace(document.RootElement.GetProperty("access_token").GetString()));
    }

    [Fact]
    public async Task AdminLogin_RequiresTwoFactorThenIssuesTenantClaims()
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await ResetAdminAccountAsync();
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        publisher.Clear();

        var loginPage = await client.GetStringAsync("/admin/account/login");
        var loginResponse = await client.PostAsync("/admin/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "admin",
            ["Input.Password"] = _factory.SeedOptions.Admin.Password,
            ["__RequestVerificationToken"] = HtmlForm.Token(loginPage)
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        Assert.Contains("/admin/account/login-with-2fa", loginResponse.Headers.Location?.OriginalString);
        Assert.Contains(publisher.Messages, message => message is AdminTwoFactorCodeIssued issued && issued.Email == "admin@blogopedia.dev");

        var twoFactorPage = await client.GetStringAsync(loginResponse.Headers.Location);
        Assert.Contains("verification code issued", twoFactorPage, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("data-resend-wait=", twoFactorPage, StringComparison.Ordinal);
        var firstCode = await CurrentAdminTwoFactorCodeAsync();
        var blockedResend = await client.PostAsync("/admin/account/login-with-2fa?handler=Resend", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
        }));
        Assert.Equal(HttpStatusCode.OK, blockedResend.StatusCode);
        var blockedHtml = await blockedResend.Content.ReadAsStringAsync();
        Assert.Contains("You can resend the code in", blockedHtml, StringComparison.Ordinal);
        Assert.Equal(firstCode, await CurrentAdminTwoFactorCodeAsync());
        Assert.Single(publisher.Messages.OfType<AdminTwoFactorCodeIssued>());

        twoFactorPage = await client.GetStringAsync("/admin/account/login-with-2fa");
        using var ajaxBlocked = new HttpRequestMessage(HttpMethod.Post, "/admin/account/login-with-2fa?handler=Resend")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
            })
        };
        ajaxBlocked.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");
        ajaxBlocked.Headers.Accept.ParseAdd("application/json");
        using var ajaxBlockedResponse = await client.SendAsync(ajaxBlocked);
        var ajaxBlockedJson = await ajaxBlockedResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, ajaxBlockedResponse.StatusCode);
        Assert.Contains("You can resend the code in", ajaxBlockedJson, StringComparison.Ordinal);
        Assert.Equal(firstCode, await CurrentAdminTwoFactorCodeAsync());
        Assert.Single(publisher.Messages.OfType<AdminTwoFactorCodeIssued>());

        await AllowAdminTwoFactorResendAsync();
        twoFactorPage = await client.GetStringAsync("/admin/account/login-with-2fa");
        using var ajaxResend = new HttpRequestMessage(HttpMethod.Post, "/admin/account/login-with-2fa?handler=Resend")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
            })
        };
        ajaxResend.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");
        ajaxResend.Headers.Accept.ParseAdd("application/json");
        using var resendResponse = await client.SendAsync(ajaxResend);
        var resendJson = await resendResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, resendResponse.StatusCode);
        Assert.Contains("A new verification code was issued.", resendJson, StringComparison.Ordinal);
        var resentCode = await CurrentAdminTwoFactorCodeAsync();
        Assert.NotEqual(firstCode, resentCode);
        Assert.Equal(2, publisher.Messages.OfType<AdminTwoFactorCodeIssued>().Count());

        twoFactorPage = await client.GetStringAsync("/admin/account/login-with-2fa");
        Assert.Contains("A new verification code was issued.", twoFactorPage, StringComparison.Ordinal);
        var twoFactorResponse = await client.PostAsync("/admin/account/login-with-2fa", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Code"] = resentCode,
            ["__RequestVerificationToken"] = HtmlForm.Token(twoFactorPage)
        }));
        Assert.Equal(HttpStatusCode.Redirect, twoFactorResponse.StatusCode);

        var token = await CompletePkceLoginAsync(client);
        var payload = DecodeJwt(token);
        Assert.Equal(Tenants.Admin, payload.GetProperty(ClaimNames.Tenant).GetString());
        Assert.Contains(Roles.Admin, ReadClaimValues(payload, ClaimNames.Role));
        Assert.Contains(Permissions.Admin.StaffManage, ReadClaimValues(payload, ClaimNames.Permission));
        Assert.False(payload.TryGetProperty("password", out _));

        var logoutPage = await client.GetStringAsync("/admin/account/logout");
        var logoutResponse = await client.PostAsync("/admin/account/logout", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = HtmlForm.Token(logoutPage)
        }));
        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);

        var secondLoginPage = await client.GetStringAsync("/admin/account/login");
        var secondLogin = await client.PostAsync("/admin/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "admin",
            ["Input.Password"] = _factory.SeedOptions.Admin.Password,
            ["__RequestVerificationToken"] = HtmlForm.Token(secondLoginPage)
        }));
        Assert.Equal(HttpStatusCode.Redirect, secondLogin.StatusCode);
        Assert.Contains("/admin/account/login-with-2fa", secondLogin.Headers.Location?.OriginalString);

        var secondTwoFactorPage = await client.GetStringAsync(secondLogin.Headers.Location);
        using var ajaxTwoFactor = new HttpRequestMessage(HttpMethod.Post, "/admin/account/login-with-2fa")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Code"] = await CurrentAdminTwoFactorCodeAsync(),
                ["__RequestVerificationToken"] = HtmlForm.Token(secondTwoFactorPage)
            })
        };
        ajaxTwoFactor.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");
        ajaxTwoFactor.Headers.Accept.ParseAdd("application/json");
        using var secondTwoFactorResponse = await client.SendAsync(ajaxTwoFactor);
        var secondTwoFactorJson = await secondTwoFactorResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, secondTwoFactorResponse.StatusCode);
        Assert.Contains("\"redirectUrl\":\"/\"", secondTwoFactorJson, StringComparison.Ordinal);
        Assert.DoesNotContain("~/", secondTwoFactorJson, StringComparison.Ordinal);

        var secondToken = await CompletePkceLoginAsync(client);
        var secondPayload = DecodeJwt(secondToken);
        Assert.Equal(Tenants.Admin, secondPayload.GetProperty(ClaimNames.Tenant).GetString());
    }

    [Fact]
    public async Task ForgotPassword_AllowsResetAndPublishesResetEvent()
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        publisher.Clear();
        var forgotPage = await client.GetStringAsync("/admin/account/forgot-password");
        var forgotResponse = await client.PostAsync("/admin/account/forgot-password", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = "manager@blogopedia.dev",
            ["__RequestVerificationToken"] = HtmlForm.Token(forgotPage)
        }));
        Assert.Equal(HttpStatusCode.OK, forgotResponse.StatusCode);
        var confirmation = await forgotResponse.Content.ReadAsStringAsync();
        Assert.Contains("reset link was issued", confirmation, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(publisher.Messages, message => message is AdminPasswordResetRequested reset && reset.Email == "manager@blogopedia.dev");

        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var user = await users.FindByEmailAsync("manager@blogopedia.dev");
        Assert.NotNull(user);
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

        var resetPage = await client.GetStringAsync($"/admin/account/reset-password?userId={user.Id}&token={encoded}");
        var resetResponse = await client.PostAsync("/admin/account/reset-password", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.UserId"] = user.Id,
            ["Input.Token"] = encoded,
            ["Input.Password"] = "Blogopedia-Manager-2!",
            ["Input.ConfirmPassword"] = "Blogopedia-Manager-2!",
            ["__RequestVerificationToken"] = HtmlForm.Token(resetPage)
        }));
        var resetHtml = await resetResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);
        Assert.Contains("Password updated", resetHtml, StringComparison.OrdinalIgnoreCase);

        using var restoreScope = _factory.Services.CreateScope();
        var restoreUsers = restoreScope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var current = await restoreUsers.FindByEmailAsync("manager@blogopedia.dev");
        Assert.NotNull(current);
        var restored = await restoreUsers.ResetPasswordAsync(current, await restoreUsers.GeneratePasswordResetTokenAsync(current), _factory.SeedOptions.ContentManager.Password);
        Assert.True(restored.Succeeded, string.Join(", ", restored.Errors.Select(error => error.Description)));
    }

    private async Task ResetAdminAccountAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var user = await users.FindByNameAsync("admin");
        Assert.NotNull(user);
        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);
        user.TwoFactorEnabled = true;
        user.TwoFactorChannel = AdminSecurityChannels.Email;
        user.PhoneNumber = null;
        user.PhoneNumberConfirmed = false;
        await users.UpdateAsync(user);
        await users.RemoveAuthenticationTokenAsync(user, AdminTwoFactorCodeService.TokenProvider, AdminTwoFactorCodeService.TokenName);
        await users.RemoveAuthenticationTokenAsync(user, AdminTwoFactorCodeService.TokenProvider, AdminTwoFactorCodeService.IssuedAtTokenName);
        if (!await users.CheckPasswordAsync(user, _factory.SeedOptions.Admin.Password))
        {
            var restored = await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), _factory.SeedOptions.Admin.Password);
            Assert.True(restored.Succeeded, string.Join(", ", restored.Errors.Select(error => error.Description)));
        }
    }

    private async Task AllowAdminTwoFactorResendAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var user = await users.FindByNameAsync("admin");
        Assert.NotNull(user);
        var issuedAt = DateTimeOffset.UtcNow.AddMinutes(-2).ToUnixTimeSeconds().ToString();
        var stored = await users.SetAuthenticationTokenAsync(
            user,
            AdminTwoFactorCodeService.TokenProvider,
            AdminTwoFactorCodeService.IssuedAtTokenName,
            issuedAt);
        Assert.True(stored.Succeeded, string.Join(", ", stored.Errors.Select(error => error.Description)));
    }

    private async Task<string> CurrentAdminTwoFactorCodeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var inbox = scope.ServiceProvider.GetRequiredService<AdminTwoFactorCodeInbox>();
        var user = await users.FindByNameAsync("admin");
        Assert.NotNull(user);
        Assert.True(inbox.TryGet(user.Id, out var code));
        Assert.Matches("^[0-9]{6}$", code);
        return code;
    }

    private static async Task<string> CompletePkceLoginAsync(HttpClient client)
    {
        var (verifier, challenge) = Pkce.Create();
        var authorize = "/connect/authorize" +
            "?client_id=blogopedia-admin-spa" +
            "&redirect_uri=" + Uri.EscapeDataString("http://localhost:4200/auth/callback") +
            "&response_type=code" +
            "&scope=" + Uri.EscapeDataString("openid profile email roles permissions blogopedia.api offline_access") +
            "&code_challenge=" + challenge +
            "&code_challenge_method=S256" +
            "&state=test-state";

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
            ["client_id"] = Clients.AdminSpa,
            ["code"] = code,
            ["redirect_uri"] = "http://localhost:4200/auth/callback",
            ["code_verifier"] = verifier
        }));
        var json = await tokenResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("access_token").GetString()!;
    }

    private static JsonElement DecodeJwt(string token)
    {
        var payload = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        return JsonDocument.Parse(Convert.FromBase64String(payload)).RootElement.Clone();
    }

    private static IReadOnlyList<string> ReadClaimValues(JsonElement payload, string claim)
    {
        if (!payload.TryGetProperty(claim, out var value))
        {
            return [];
        }

        return value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().Select(item => item.GetString() ?? string.Empty).ToArray()
            : [value.GetString() ?? string.Empty];
    }
}
