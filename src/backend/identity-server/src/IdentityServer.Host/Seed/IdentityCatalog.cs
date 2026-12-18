using Blogopedia.Contracts.Constants;
using Duende.IdentityServer.Models;
using IdentityServer.Host.Configuration;

namespace IdentityServer.Host.Seed;

public static class IdentityCatalog
{
    public static IEnumerable<IdentityResource> IdentityResources =>
    [
        new IdentityResources.OpenId(),
        new IdentityResources.Profile(),
        new IdentityResources.Email(),
        new IdentityResource(Scopes.Roles, "Roles", [ClaimNames.Role]),
        new IdentityResource(Scopes.Permissions, "Permissions", [ClaimNames.Permission])
    ];

    public static IEnumerable<ApiScope> ApiScopes =>
    [
        new ApiScope(Scopes.BlogopediaApi, "Blogopedia API"),
        new ApiScope(Scopes.IdentityInternal, "Identity internal"),
        new ApiScope(Scopes.ContentInternal, "Content internal"),
        new ApiScope(Scopes.MediaInternal, "Media internal"),
        new ApiScope(Scopes.CommentsInternal, "Comments internal"),
        new ApiScope(Scopes.EngagementInternal, "Engagement internal"),
        new ApiScope(Scopes.SearchInternal, "Search internal"),
        new ApiScope(Scopes.NotificationsInternal, "Notifications internal"),
        new ApiScope(Scopes.SettingsInternal, "Settings internal"),
        new ApiScope(Scopes.AuditInternal, "Audit internal")
    ];

    public static IEnumerable<ApiResource> ApiResources =>
    [
        new ApiResource(Audiences.BlogopediaApi, "Blogopedia API")
        {
            Scopes = { Scopes.BlogopediaApi },
            UserClaims = { ClaimNames.Role, ClaimNames.Permission, ClaimNames.Tenant, ClaimNames.Email, ClaimNames.Name }
        },
        new ApiResource(Audiences.BlogopediaInternal, "Blogopedia internal")
        {
            Scopes =
            {
                Scopes.IdentityInternal,
                Scopes.ContentInternal,
                Scopes.MediaInternal,
                Scopes.CommentsInternal,
                Scopes.EngagementInternal,
                Scopes.SearchInternal,
                Scopes.NotificationsInternal,
                Scopes.SettingsInternal,
                Scopes.AuditInternal
            }
        }
    ];

    public static readonly IReadOnlySet<string> SystemIdentityResourceNames =
        IdentityResources.Select(resource => resource.Name).ToHashSet(StringComparer.Ordinal);

    public static readonly IReadOnlySet<string> SystemApiScopeNames =
        ApiScopes.Select(scope => scope.Name).ToHashSet(StringComparer.Ordinal);

    public static readonly IReadOnlySet<string> SystemApiResourceNames =
        ApiResources.Select(resource => resource.Name).ToHashSet(StringComparer.Ordinal);

    public static readonly IReadOnlySet<string> SystemClientIds =
        CreateClients(new IdentityClientOptions()).Select(client => client.ClientId).ToHashSet(StringComparer.Ordinal);

    public static IEnumerable<Client> CreateClients(IdentityClientOptions options) =>
    [
        CreateSpaClient(Blogopedia.Contracts.Constants.Clients.AdminSpa, "Blogopedia Admin SPA", Tenants.Admin, options.AdminSpaRedirectUris, options.AdminSpaPostLogoutRedirectUris),
        CreateSpaClient(Blogopedia.Contracts.Constants.Clients.UserSpa, "Blogopedia User SPA", Tenants.User, options.UserSpaRedirectUris, options.UserSpaPostLogoutRedirectUris),
        new Client
        {
            ClientId = Blogopedia.Contracts.Constants.Clients.Content,
            ClientName = "Content Service",
            AllowedGrantTypes = GrantTypes.ClientCredentials,
            ClientSecrets = { new Secret(options.MachineClientSecret.Sha256()) },
            AllowedScopes = { Scopes.ContentInternal, Scopes.IdentityInternal }
        }
    ];

    private static Client CreateSpaClient(string clientId, string name, string tenant, IEnumerable<string> redirects, IEnumerable<string> postLogout)
    {
        return new Client
        {
            ClientId = clientId,
            ClientName = name,
            Properties = { [IdentityClientProperties.Tenant] = tenant },
            AllowedGrantTypes = GrantTypes.Code,
            RequireClientSecret = false,
            RequirePkce = true,
            AllowOfflineAccess = true,
            RefreshTokenUsage = TokenUsage.OneTimeOnly,
            RedirectUris = redirects.Distinct().ToList(),
            PostLogoutRedirectUris = postLogout.Distinct().ToList(),
            AllowedCorsOrigins = postLogout
                .Select(uri => new Uri(uri).GetLeftPart(UriPartial.Authority))
                .Distinct()
                .ToList(),
            AllowedScopes =
            {
                Scopes.OpenId,
                Scopes.Profile,
                Scopes.Email,
                Scopes.Roles,
                Scopes.Permissions,
                Scopes.BlogopediaApi,
                Scopes.OfflineAccess
            }
        };
    }
}
