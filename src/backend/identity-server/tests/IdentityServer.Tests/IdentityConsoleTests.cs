using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using Duende.IdentityServer;
using Duende.IdentityServer.EntityFramework.DbContexts;
using Duende.IdentityServer.Models;
using IdentityServer.Host.Data;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityServer.Tests;

[Collection("identity-server")]
public sealed class IdentityConsoleTests
{
    private const string IdentityAdminUserName = "identity-admin";
    private const string TestPrefix = "test-console";
    private static readonly IdentityConfigActor TestActor = new("test-actor", "test-correlation");
    private readonly IdentityServerFixture _factory;

    private string IdentityAdminPassword => _factory.SeedOptions.IdentityAdmin.Password;

    public IdentityConsoleTests(IdentityServerFixture factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/admin/identity")]
    [InlineData("/admin/identity/clients")]
    [InlineData("/admin/identity/clients/new")]
    [InlineData("/admin/identity/api-scopes")]
    public async Task ConsolePages_RedirectAnonymousUsersToAdminLogin(string path)
    {
        using var client = _factory.CreateClient(new() { AllowAutoRedirect = false });

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/admin/account/login", response.Headers.Location?.OriginalString, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("manager")]
    [InlineData("admin")]
    public async Task ConsolePages_ForbidBlogAdminsWithoutIdentityPermissions(string userName)
    {
        var password = _factory.SeedPassword(userName);
        await ResetAccountAsync(userName, password);
        using var client = await SignInAsync(userName, password);

        var response = await client.GetAsync("/admin/identity");

        AssertForbidden(response);
        var home = await client.GetStringAsync("/");
        Assert.DoesNotContain("Identity console", home, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConsolePages_RenderForIdentityAdmin_WithNavLinkAndLockedEditing()
    {
        await ResetAccountAsync(IdentityAdminUserName, IdentityAdminPassword);
        using var client = await SignInAsync(IdentityAdminUserName, IdentityAdminPassword);

        var home = await client.GetStringAsync("/");
        Assert.Contains("/admin/identity", home, StringComparison.Ordinal);
        Assert.Contains("Identity console", home, StringComparison.Ordinal);

        foreach (var path in new[]
                 {
                     "/admin/identity",
                     "/admin/identity/clients",
                     "/admin/identity/clients/new",
                     "/admin/identity/api-resources",
                     "/admin/identity/api-scopes",
                     "/admin/identity/identity-resources"
                 })
        {
            var response = await client.GetAsync(path);
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path} returned {(int)response.StatusCode}");
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("Editing locked", html, StringComparison.Ordinal);
        }

        var clients = await client.GetStringAsync("/admin/identity/clients");
        Assert.Contains(Clients.AdminSpa, clients, StringComparison.Ordinal);
        Assert.Contains(Clients.UserSpa, clients, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConsolePages_Return404_WhenFeatureFlagIsOff()
    {
        using var disabled = _factory.WithWebHostBuilder(builder => builder.UseSetting("IdentityAdmin:Enabled", "false"));
        using var client = disabled.CreateClient(new() { AllowAutoRedirect = false });

        var response = await client.GetAsync("/admin/identity");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ConsolePages_RevokingRolePermission_TakesEffectWithoutReSignIn()
    {
        await ResetAccountAsync(IdentityAdminUserName, IdentityAdminPassword);
        using var client = await SignInAsync(IdentityAdminUserName, IdentityAdminPassword);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/admin/identity")).StatusCode);

        await SetIdentityAdminPermissionAsync(Permissions.Admin.IdentityConfigRead, granted: false);
        try
        {
            AssertForbidden(await client.GetAsync("/admin/identity"));
        }
        finally
        {
            await SetIdentityAdminPermissionAsync(Permissions.Admin.IdentityConfigRead, granted: true);
        }

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/admin/identity")).StatusCode);
    }

    [Fact]
    public async Task Writes_AreRejectedUntilStepUpUnlock_ThenScopeCrudPublishesAuditEvents()
    {
        await CleanupTestEntitiesAsync();
        await ResetAccountAsync(IdentityAdminUserName, IdentityAdminPassword);
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        using var client = await SignInAsync(IdentityAdminUserName, IdentityAdminPassword);
        var scopeName = $"{TestPrefix}.internal";

        try
        {
            var page = await client.GetStringAsync("/admin/identity/api-scopes");
            using var lockedResponse = await client.SendAsync(CreateAjaxPost(
                "/admin/identity/api-scopes?handler=Create",
                new Dictionary<string, string>
                {
                    ["Input.Name"] = scopeName,
                    ["Input.Enabled"] = "true",
                    ["Input.ShowInDiscoveryDocument"] = "true",
                    ["__RequestVerificationToken"] = HtmlForm.Token(page)
                }));
            Assert.Equal(HttpStatusCode.BadRequest, lockedResponse.StatusCode);
            Assert.Contains("Editing is locked", await lockedResponse.Content.ReadAsStringAsync(), StringComparison.Ordinal);

            using var wrongCode = await client.SendAsync(CreateAjaxPost(
                "/admin/identity?handler=Unlock",
                new Dictionary<string, string>
                {
                    ["UnlockInput.Code"] = "000000",
                    ["__RequestVerificationToken"] = HtmlForm.Token(page)
                }));
            Assert.Equal(HttpStatusCode.BadRequest, wrongCode.StatusCode);

            publisher.Clear();
            await UnlockAsync(client, page);
            Assert.Contains(
                publisher.Messages,
                message => message is AdminSecurityCodeIssued issued
                           && issued.Purpose == AdminSecurityPurposes.IdentityConfigChange);

            page = await client.GetStringAsync("/admin/identity/api-scopes");
            Assert.Contains("Editing unlocked until", page, StringComparison.Ordinal);

            publisher.Clear();
            var createUrl = await PostForRedirectAsync(client, "/admin/identity/api-scopes?handler=Create", page, new Dictionary<string, string>
            {
                ["Input.Name"] = scopeName,
                ["Input.DisplayName"] = "Console test scope",
                ["Input.Enabled"] = "true",
                ["Input.ShowInDiscoveryDocument"] = "true"
            });
            Assert.Matches("^/admin/identity/api-scopes/[0-9]+$", createUrl);
            AssertAudit(publisher, IdentityConfigEntityTypes.ApiScope, scopeName, IdentityConfigActions.Created);

            var editPage = await client.GetStringAsync(createUrl);
            Assert.Contains("API scope test-console.internal created.", editPage, StringComparison.Ordinal);

            using var duplicate = await client.SendAsync(CreateAjaxPost(
                "/admin/identity/api-scopes?handler=Create",
                new Dictionary<string, string>
                {
                    ["Input.Name"] = scopeName,
                    ["Input.Enabled"] = "true",
                    ["__RequestVerificationToken"] = HtmlForm.Token(page)
                }));
            Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
            Assert.Contains("Input.Name", await duplicate.Content.ReadAsStringAsync(), StringComparison.Ordinal);

            using var wrongConfirm = await client.SendAsync(CreateAjaxPost(
                $"{createUrl}?handler=Delete",
                new Dictionary<string, string>
                {
                    ["DeleteInput.ConfirmName"] = "something-else",
                    ["__RequestVerificationToken"] = HtmlForm.Token(editPage)
                }));
            Assert.Equal(HttpStatusCode.BadRequest, wrongConfirm.StatusCode);
            Assert.Contains("DeleteInput.ConfirmName", await wrongConfirm.Content.ReadAsStringAsync(), StringComparison.Ordinal);

            publisher.Clear();
            var deleteUrl = await PostForRedirectAsync(client, $"{createUrl}?handler=Delete", editPage, new Dictionary<string, string>
            {
                ["DeleteInput.ConfirmName"] = scopeName
            });
            Assert.Equal("/admin/identity/api-scopes", deleteUrl);
            AssertAudit(publisher, IdentityConfigEntityTypes.ApiScope, scopeName, IdentityConfigActions.Deleted);

            var systemScopeId = await FindApiScopeIdAsync(Scopes.BlogopediaApi);
            var systemPage = await client.GetStringAsync($"/admin/identity/api-scopes/{systemScopeId}");
            Assert.DoesNotContain("Delete API scope", systemPage, StringComparison.Ordinal);
            using var systemDelete = await client.SendAsync(CreateAjaxPost(
                $"/admin/identity/api-scopes/{systemScopeId}?handler=Delete",
                new Dictionary<string, string>
                {
                    ["DeleteInput.ConfirmName"] = Scopes.BlogopediaApi,
                    ["__RequestVerificationToken"] = HtmlForm.Token(systemPage)
                }));
            Assert.Equal(HttpStatusCode.BadRequest, systemDelete.StatusCode);
            Assert.Contains("cannot be deleted", await systemDelete.Content.ReadAsStringAsync(), StringComparison.Ordinal);
            Assert.NotEqual(0, await FindApiScopeIdAsync(Scopes.BlogopediaApi));

            var lockUrl = await PostForRedirectAsync(client, "/admin/identity?handler=Lock&returnUrl=%2Fadmin%2Fidentity%2Fapi-scopes", page, new Dictionary<string, string>());
            Assert.Equal("/admin/identity/api-scopes", lockUrl);
            Assert.Contains("Editing locked", await client.GetStringAsync("/admin/identity/api-scopes"), StringComparison.Ordinal);
        }
        finally
        {
            await CleanupTestEntitiesAsync();
            await ResetAccountAsync(IdentityAdminUserName, IdentityAdminPassword);
        }
    }

    [Fact]
    public async Task ClientRules_RejectUnsafeShapes()
    {
        await CleanupTestEntitiesAsync();
        using var scope = _factory.Services.CreateScope();
        var config = scope.ServiceProvider.GetRequiredService<IdentityConfigurationService>();

        try
        {
            var machineWithOpenId = await config.CreateClientAsync(new ClientCreateInput
            {
                Template = IdentityClientTemplates.Machine,
                ClientId = $"{TestPrefix}-machine-openid",
                ClientName = "Machine with openid",
                AllowedScopes = [IdentityServerConstants.StandardScopes.OpenId]
            }, canCreateSecret: true, TestActor, CancellationToken.None);
            Assert.False(machineWithOpenId.Succeeded);
            Assert.True(machineWithOpenId.Errors.ContainsKey(nameof(ClientCreateInput.AllowedScopes)));

            var wildcardRedirect = await config.CreateClientAsync(new ClientCreateInput
            {
                Template = IdentityClientTemplates.Spa,
                ClientId = $"{TestPrefix}-wildcard",
                ClientName = "Wildcard SPA",
                Tenant = Tenants.User,
                RedirectUris = "https://*.blogopedia.dev/callback",
                AllowedScopes = [IdentityServerConstants.StandardScopes.OpenId]
            }, canCreateSecret: true, TestActor, CancellationToken.None);
            Assert.False(wildcardRedirect.Succeeded);
            Assert.True(wildcardRedirect.Errors.ContainsKey(nameof(ClientCreateInput.RedirectUris)));

            var httpRemote = await config.CreateClientAsync(new ClientCreateInput
            {
                Template = IdentityClientTemplates.Spa,
                ClientId = $"{TestPrefix}-http",
                ClientName = "HTTP SPA",
                Tenant = Tenants.User,
                RedirectUris = "http://blogopedia.example.com/callback",
                AllowedScopes = [IdentityServerConstants.StandardScopes.OpenId]
            }, canCreateSecret: true, TestActor, CancellationToken.None);
            Assert.False(httpRemote.Succeeded);
            Assert.True(httpRemote.Errors.ContainsKey(nameof(ClientCreateInput.RedirectUris)));

            var spaWithoutTenant = await config.CreateClientAsync(new ClientCreateInput
            {
                Template = IdentityClientTemplates.Spa,
                ClientId = $"{TestPrefix}-no-tenant",
                ClientName = "SPA without tenant",
                RedirectUris = "http://localhost:4400/callback",
                AllowedScopes = [IdentityServerConstants.StandardScopes.OpenId]
            }, canCreateSecret: true, TestActor, CancellationToken.None);
            Assert.False(spaWithoutTenant.Succeeded);
            Assert.True(spaWithoutTenant.Errors.ContainsKey(nameof(ClientCreateInput.Tenant)));

            var webWithoutSecretPermission = await config.CreateClientAsync(new ClientCreateInput
            {
                Template = IdentityClientTemplates.Web,
                ClientId = $"{TestPrefix}-web",
                ClientName = "Web without secret permission",
                Tenant = Tenants.User,
                RedirectUris = "https://localhost:5300/signin-oidc",
                AllowedScopes = [IdentityServerConstants.StandardScopes.OpenId]
            }, canCreateSecret: false, TestActor, CancellationToken.None);
            Assert.False(webWithoutSecretPermission.Succeeded);

            var spa = await config.CreateClientAsync(new ClientCreateInput
            {
                Template = IdentityClientTemplates.Spa,
                ClientId = $"{TestPrefix}-spa",
                ClientName = "Console test SPA",
                Tenant = Tenants.User,
                RedirectUris = "http://localhost:4400/auth/callback",
                PostLogoutRedirectUris = "http://localhost:4400/",
                AllowedScopes = [IdentityServerConstants.StandardScopes.OpenId, IdentityServerConstants.StandardScopes.Profile],
                AllowOfflineAccess = true
            }, canCreateSecret: false, TestActor, CancellationToken.None);
            Assert.True(spa.Succeeded, string.Join(", ", spa.Errors.Values));
            Assert.Null(spa.GeneratedSecret);

            var detail = await config.GetClientAsync(spa.EntityId!.Value, CancellationToken.None);
            Assert.NotNull(detail);
            Assert.Equal([IdentityGrantTypes.AuthorizationCode], detail.Settings.GrantTypes);
            Assert.Equal(Tenants.User, detail.Settings.Tenant);
            Assert.Equal("http://localhost:4400", detail.Settings.AllowedCorsOrigins);

            detail.Settings.GrantTypes = [IdentityGrantTypes.AuthorizationCode, IdentityGrantTypes.ClientCredentials];
            var publicWithClientCredentials = await config.UpdateClientAsync(detail.Id, detail.Settings, TestActor, CancellationToken.None);
            Assert.False(publicWithClientCredentials.Succeeded);
            Assert.True(publicWithClientCredentials.Errors.ContainsKey(nameof(ClientSettingsInput.GrantTypes)));

            detail.Settings.GrantTypes = [IdentityGrantTypes.AuthorizationCode, GrantType.Implicit];
            var implicitGrant = await config.UpdateClientAsync(detail.Id, detail.Settings, TestActor, CancellationToken.None);
            Assert.False(implicitGrant.Succeeded);
            Assert.True(implicitGrant.Errors.ContainsKey(nameof(ClientSettingsInput.GrantTypes)));

            detail.Settings.GrantTypes = [IdentityGrantTypes.AuthorizationCode];
            detail.Settings.RefreshTokenUsage = nameof(TokenUsage.ReUse);
            var reusableRefresh = await config.UpdateClientAsync(detail.Id, detail.Settings, TestActor, CancellationToken.None);
            Assert.False(reusableRefresh.Succeeded);
            Assert.True(reusableRefresh.Errors.ContainsKey(nameof(ClientSettingsInput.RefreshTokenUsage)));

            var systemClientId = await FindClientIdAsync(Clients.AdminSpa);
            var systemDetail = await config.GetClientAsync(systemClientId, CancellationToken.None);
            Assert.NotNull(systemDetail);
            Assert.True(systemDetail.IsSystem);
            Assert.Equal(Tenants.Admin, systemDetail.Settings.Tenant);
            Assert.False((await config.DeleteClientAsync(systemClientId, TestActor, CancellationToken.None)).Succeeded);
            systemDetail.Settings.Enabled = false;
            var disableSystem = await config.UpdateClientAsync(systemClientId, systemDetail.Settings, TestActor, CancellationToken.None);
            Assert.False(disableSystem.Succeeded);
            Assert.True(disableSystem.Errors.ContainsKey(nameof(ClientSettingsInput.Enabled)));
        }
        finally
        {
            await CleanupTestEntitiesAsync();
        }
    }

    [Fact]
    public async Task MachineClient_CreatedFromConsole_ShowsSecretOnce_StoresHash_AndGetsClientCredentialsToken()
    {
        await CleanupTestEntitiesAsync();
        await ResetAccountAsync(IdentityAdminUserName, IdentityAdminPassword);
        var publisher = _factory.Services.GetRequiredService<RecordingIdentityEmailEventPublisher>();
        using var client = await SignInAsync(IdentityAdminUserName, IdentityAdminPassword);
        var scopeName = $"{TestPrefix}.internal";
        var resourceName = $"{TestPrefix}-api";
        var clientId = $"{TestPrefix}-worker";

        try
        {
            var page = await client.GetStringAsync("/admin/identity");
            await UnlockAsync(client, page);

            page = await client.GetStringAsync("/admin/identity/api-scopes");
            await PostForRedirectAsync(client, "/admin/identity/api-scopes?handler=Create", page, new Dictionary<string, string>
            {
                ["Input.Name"] = scopeName,
                ["Input.Enabled"] = "true",
                ["Input.ShowInDiscoveryDocument"] = "true"
            });

            page = await client.GetStringAsync("/admin/identity/api-resources");
            Assert.Contains(scopeName, page, StringComparison.Ordinal);
            var resourceUrl = await PostForRedirectAsync(client, "/admin/identity/api-resources?handler=Create", page, new Dictionary<string, string>
            {
                ["Input.Name"] = resourceName,
                ["Input.Scopes"] = scopeName,
                ["Input.Enabled"] = "true",
                ["Input.ShowInDiscoveryDocument"] = "true"
            });
            Assert.Matches("^/admin/identity/api-resources/[0-9]+$", resourceUrl);

            publisher.Clear();
            page = await client.GetStringAsync("/admin/identity/clients/new");
            var clientUrl = await PostForRedirectAsync(client, "/admin/identity/clients/new", page, new Dictionary<string, string>
            {
                ["Input.Template"] = IdentityClientTemplates.Machine,
                ["Input.ClientId"] = clientId,
                ["Input.ClientName"] = "Console test worker",
                ["Input.AllowedScopes"] = scopeName,
                ["Input.SecretDescription"] = "Integration test"
            });
            Assert.Matches("^/admin/identity/clients/[0-9]+$", clientUrl);
            AssertAudit(publisher, IdentityConfigEntityTypes.Client, clientId, IdentityConfigActions.Created);
            AssertAudit(publisher, IdentityConfigEntityTypes.ClientSecret, clientId, IdentityConfigActions.SecretCreated);

            var firstView = await client.GetStringAsync(clientUrl);
            var secretMatch = Regex.Match(firstView, "<code class=\"bp-secret-value\">([^<]+)</code>");
            Assert.True(secretMatch.Success, "Generated secret was not shown after creation.");
            var rawSecret = WebUtility.HtmlDecode(secretMatch.Groups[1].Value);

            var secondView = await client.GetStringAsync(clientUrl);
            Assert.DoesNotContain(rawSecret, secondView, StringComparison.Ordinal);
            Assert.DoesNotContain("bp-secret-value", secondView, StringComparison.Ordinal);

            var storedSecret = await StoredSecretValueAsync(clientId);
            Assert.NotEqual(rawSecret, storedSecret);
            Assert.Equal(rawSecret.Sha256(), storedSecret);

            using var tokenClient = _factory.CreateClient();
            using var tokenResponse = await tokenClient.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = clientId,
                ["client_secret"] = rawSecret,
                ["scope"] = scopeName
            }));
            var tokenJson = await tokenResponse.Content.ReadAsStringAsync();
            Assert.True(tokenResponse.StatusCode == HttpStatusCode.OK, tokenJson);
            using (var document = JsonDocument.Parse(tokenJson))
            {
                var accessToken = document.RootElement.GetProperty("access_token").GetString();
                Assert.False(string.IsNullOrWhiteSpace(accessToken));
                var payload = DecodeJwtPayload(accessToken!);
                Assert.Contains(resourceName, payload, StringComparison.Ordinal);
                Assert.Contains(scopeName, payload, StringComparison.Ordinal);
            }

            using var wrongSecret = await tokenClient.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = clientId,
                ["client_secret"] = "not-the-secret",
                ["scope"] = scopeName
            }));
            Assert.Equal(HttpStatusCode.BadRequest, wrongSecret.StatusCode);

            var revokeMatch = Regex.Match(secondView, "action=\"[^\"]*handler=RevokeSecret[^\"]*secretId=([0-9]+)|action=\"[^\"]*secretId=([0-9]+)[^\"]*handler=RevokeSecret");
            Assert.True(revokeMatch.Success, "Revoke form was not rendered.");
            using var revokeLast = await client.SendAsync(CreateAjaxPost(
                $"{clientUrl}?handler=RevokeSecret&secretId={(revokeMatch.Groups[1].Success ? revokeMatch.Groups[1].Value : revokeMatch.Groups[2].Value)}",
                new Dictionary<string, string> { ["__RequestVerificationToken"] = HtmlForm.Token(secondView) }));
            Assert.Equal(HttpStatusCode.BadRequest, revokeLast.StatusCode);
            Assert.Contains("replacement secret", await revokeLast.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }
        finally
        {
            await CleanupTestEntitiesAsync();
            await ResetAccountAsync(IdentityAdminUserName, IdentityAdminPassword);
        }
    }

    private async Task UnlockAsync(HttpClient client, string page)
    {
        await AllowResendAsync(IdentityAdminUserName, AdminSecurityPurposes.IdentityConfigChange);
        using var sendResponse = await client.SendAsync(CreateAjaxPost(
            "/admin/identity?handler=SendUnlockCode",
            new Dictionary<string, string> { ["__RequestVerificationToken"] = HtmlForm.Token(page) }));
        var sendJson = await sendResponse.Content.ReadAsStringAsync();
        Assert.True(sendResponse.StatusCode == HttpStatusCode.OK, sendJson);
        Assert.Contains("Verification code sent", sendJson, StringComparison.Ordinal);

        var code = await CurrentCodeAsync(IdentityAdminUserName, AdminSecurityPurposes.IdentityConfigChange);
        var redirect = await PostForRedirectAsync(client, "/admin/identity?handler=Unlock&returnUrl=%2Fadmin%2Fidentity", page, new Dictionary<string, string>
        {
            ["UnlockInput.Code"] = code
        });
        Assert.Equal("/admin/identity", redirect);
    }

    private static async Task<string> PostForRedirectAsync(
        HttpClient client,
        string url,
        string page,
        IDictionary<string, string> fields)
    {
        var form = new Dictionary<string, string>(fields)
        {
            ["__RequestVerificationToken"] = HtmlForm.Token(page)
        };
        using var response = await client.SendAsync(CreateAjaxPost(url, form));
        var json = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{url} returned {(int)response.StatusCode}: {json}");
        using var document = JsonDocument.Parse(json);
        Assert.True(document.RootElement.TryGetProperty("redirectUrl", out var redirectUrl), json);
        return redirectUrl.GetString()!;
    }

    private static void AssertAudit(RecordingIdentityEmailEventPublisher publisher, string entityType, string entityKey, string action)
    {
        Assert.Contains(
            publisher.Messages,
            message => message is IdentityConfigurationChanged changed
                       && changed.EntityType == entityType
                       && changed.EntityKey == entityKey
                       && changed.Action == action
                       && changed.Tenant == Tenants.Admin);
    }

    private static void AssertForbidden(HttpResponseMessage response)
    {
        Assert.True(
            response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,
            $"Expected Forbidden or AccessDenied redirect, got {(int)response.StatusCode}");
        if (response.StatusCode == HttpStatusCode.Redirect)
        {
            Assert.Contains("AccessDenied", response.Headers.Location?.OriginalString, StringComparison.Ordinal);
        }
    }

    private static string DecodeJwtPayload(string jwt)
    {
        var payload = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(payload));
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

    private async Task<HttpClient> SignInAsync(string userName, string password)
    {
        var client = _factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        var loginPage = await client.GetStringAsync("/admin/account/login");
        var loginRes = await client.PostAsync("/admin/account/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = userName,
            ["Input.Password"] = password,
            ["__RequestVerificationToken"] = HtmlForm.Token(loginPage)
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginRes.StatusCode);

        var twoFactorPage = await client.GetStringAsync(loginRes.Headers.Location);
        var code = await CurrentCodeAsync(userName, AdminSecurityPurposes.Login);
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

    private async Task AllowResendAsync(string userName, string purpose)
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var user = await users.FindByNameAsync(userName);
        Assert.NotNull(user);
        await users.SetAuthenticationTokenAsync(
            user,
            AdminSecurityCodeService.TokenProvider,
            AdminSecurityCodeService.IssuedAtTokenName(purpose),
            DateTimeOffset.UtcNow.AddMinutes(-2).ToUnixTimeSeconds().ToString());
    }

    private async Task ResetAccountAsync(string userName, string password)
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var user = await users.FindByNameAsync(userName);
        Assert.NotNull(user);

        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);
        user.IsActive = true;
        user.TwoFactorEnabled = true;
        user.TwoFactorChannel = AdminSecurityChannels.Email;
        await users.UpdateAsync(user);

        foreach (var purpose in new[] { AdminSecurityPurposes.Login, AdminSecurityPurposes.IdentityConfigChange })
        {
            await users.RemoveAuthenticationTokenAsync(user, AdminSecurityCodeService.TokenProvider, AdminSecurityCodeService.CodeTokenName(purpose));
            await users.RemoveAuthenticationTokenAsync(user, AdminSecurityCodeService.TokenProvider, AdminSecurityCodeService.IssuedAtTokenName(purpose));
            await users.RemoveAuthenticationTokenAsync(user, AdminSecurityCodeService.TokenProvider, AdminSecurityCodeService.AttemptsTokenName(purpose));
        }

        await users.RemoveAuthenticationTokenAsync(user, AdminSecurityCodeService.TokenProvider, IdentityConfigStepUpService.VerifiedAtTokenName);

        if (!await users.CheckPasswordAsync(user, password))
        {
            var restored = await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), password);
            Assert.True(restored.Succeeded, string.Join(", ", restored.Errors.Select(error => error.Description)));
        }
    }

    private async Task SetIdentityAdminPermissionAsync(string permissionName, bool granted)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AdminIdentityDbContext>();
        var role = await db.Roles.SingleAsync(item => item.Name == Roles.IdentityAdmin);
        var permission = await db.Permissions.SingleAsync(item => item.Name == permissionName);
        var existing = await db.RolePermissions.SingleOrDefaultAsync(
            map => map.RoleId == role.Id && map.PermissionId == permission.Id);
        if (granted && existing is null)
        {
            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permission.Id });
        }
        else if (!granted && existing is not null)
        {
            db.RolePermissions.Remove(existing);
        }

        await db.SaveChangesAsync();
    }

    private async Task<int> FindApiScopeIdAsync(string name)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ConfigurationDbContext>();
        return await db.ApiScopes.Where(item => item.Name == name).Select(item => item.Id).SingleOrDefaultAsync();
    }

    private async Task<int> FindClientIdAsync(string clientId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ConfigurationDbContext>();
        return await db.Clients.Where(item => item.ClientId == clientId).Select(item => item.Id).SingleAsync();
    }

    private async Task<string> StoredSecretValueAsync(string clientId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ConfigurationDbContext>();
        return await db.Clients
            .Where(item => item.ClientId == clientId)
            .SelectMany(item => item.ClientSecrets)
            .Select(secret => secret.Value)
            .SingleAsync();
    }

    private async Task CleanupTestEntitiesAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ConfigurationDbContext>();
        db.Clients.RemoveRange(await db.Clients.Where(item => item.ClientId.StartsWith(TestPrefix)).ToListAsync());
        db.ApiResources.RemoveRange(await db.ApiResources.Where(item => item.Name.StartsWith(TestPrefix)).ToListAsync());
        db.ApiScopes.RemoveRange(await db.ApiScopes.Where(item => item.Name.StartsWith(TestPrefix)).ToListAsync());
        db.IdentityResources.RemoveRange(await db.IdentityResources.Where(item => item.Name.StartsWith(TestPrefix)).ToListAsync());
        await db.SaveChangesAsync();
    }
}
