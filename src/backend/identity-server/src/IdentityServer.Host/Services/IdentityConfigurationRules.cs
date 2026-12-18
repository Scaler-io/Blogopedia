using System.Text.RegularExpressions;
using Blogopedia.Contracts.Constants;
using Duende.IdentityServer.Models;

namespace IdentityServer.Host.Services;

public static partial class IdentityConfigurationRules
{
    public const int MinAccessTokenLifetime = 60;
    public const int MaxAccessTokenLifetime = 86400;
    public const int MinIdentityTokenLifetime = 60;
    public const int MaxIdentityTokenLifetime = 3600;
    public const int MinAuthorizationCodeLifetime = 30;
    public const int MaxAuthorizationCodeLifetime = 600;
    public const int MaxRefreshTokenLifetime = 7776000;
    public const int MaxSecretLifetimeDays = 730;
    public const string InternalScopeSuffix = ".internal";

    public static readonly IReadOnlyList<string> TenantChoices = [Tenants.Admin, Tenants.User];

    public static IReadOnlyList<string> ParseList(string? raw) =>
        string.IsNullOrWhiteSpace(raw)
            ? []
            : raw.Split(['\r', '\n', ',', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

    public static string JoinList(IEnumerable<string> values) => string.Join(Environment.NewLine, values);

    public static void ValidateName(string? name, string field, IDictionary<string, string> errors)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            errors.TryAdd(field, "Enter a name.");
            return;
        }

        if (!ResourceNameRegex().IsMatch(name))
        {
            errors.TryAdd(field, "Use 2-200 lowercase letters, digits, dots, colons, hyphens, or underscores, starting with a letter.");
        }
    }

    public static void ValidateClientId(string? clientId, IDictionary<string, string> errors)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            errors.TryAdd("ClientId", "Enter a client id.");
            return;
        }

        if (!ClientIdRegex().IsMatch(clientId))
        {
            errors.TryAdd("ClientId", "Use 3-100 lowercase letters, digits, dots, hyphens, or underscores, starting with a letter or digit.");
        }
    }

    public static void ValidateClaimTypes(IReadOnlyList<string> claimTypes, string field, IDictionary<string, string> errors, bool required = false)
    {
        if (required && claimTypes.Count == 0)
        {
            errors.TryAdd(field, "Add at least one user claim type.");
            return;
        }

        var invalid = claimTypes.FirstOrDefault(claim => !ClaimTypeRegex().IsMatch(claim));
        if (invalid is not null)
        {
            errors.TryAdd(field, $"\"{invalid}\" is not a valid claim type.");
        }
    }

    public static void ValidateClient(ClientShape client, IDictionary<string, string> errors)
    {
        var grants = client.GrantTypes;
        if (grants.Count == 0)
        {
            errors.TryAdd("GrantTypes", "Choose at least one grant type.");
        }

        var forbidden = grants.FirstOrDefault(grant => !IdentityGrantTypes.Allowed.Contains(grant));
        if (forbidden is not null)
        {
            errors.TryAdd("GrantTypes", $"Grant type \"{forbidden}\" is not allowed. Implicit, hybrid, and password grants are never offered.");
        }

        var usesCode = grants.Contains(IdentityGrantTypes.AuthorizationCode);
        var usesDevice = grants.Contains(IdentityGrantTypes.DeviceCode);
        var usesClientCredentials = grants.Contains(IdentityGrantTypes.ClientCredentials);
        var isInteractive = usesCode || usesDevice;
        var isMachineOnly = usesClientCredentials && !isInteractive;

        if (!client.RequireClientSecret)
        {
            if (usesClientCredentials)
            {
                errors.TryAdd("GrantTypes", "Public clients cannot use client credentials. Make the client confidential first.");
            }

            if (client.HasSecrets)
            {
                errors.TryAdd("RequireClientSecret", "Revoke every secret before making this client public.");
            }

            var internalScope = client.AllowedScopes.FirstOrDefault(IsInternalScope);
            if (internalScope is not null)
            {
                errors.TryAdd("AllowedScopes", $"Public clients cannot request the machine scope \"{internalScope}\".");
            }

            if (client.AllowOfflineAccess && client.RefreshTokenUsage != TokenUsage.OneTimeOnly)
            {
                errors.TryAdd("RefreshTokenUsage", "Public clients must rotate refresh tokens (one-time use).");
            }
        }

        if (isInteractive && !IsTenant(client.Tenant))
        {
            errors.TryAdd("Tenant", "Choose the tenant whose users sign in with this client.");
        }

        if (!isInteractive && !string.IsNullOrWhiteSpace(client.Tenant))
        {
            errors.TryAdd("Tenant", "Only interactive clients sign users in. Leave the tenant empty for machine clients.");
        }

        if (usesCode && client.RedirectUris.Count == 0)
        {
            errors.TryAdd("RedirectUris", "Add at least one exact redirect URI for the authorization code flow.");
        }

        if (!usesCode && client.RedirectUris.Count > 0)
        {
            errors.TryAdd("RedirectUris", "Redirect URIs are only used by the authorization code flow.");
        }

        ValidateUris(client.RedirectUris, "RedirectUris", client.AllowPrivateUseScheme, errors);
        ValidateUris(client.PostLogoutRedirectUris, "PostLogoutRedirectUris", client.AllowPrivateUseScheme, errors);
        ValidateOrigins(client.AllowedCorsOrigins, errors);

        if (client.AllowOfflineAccess && !isInteractive)
        {
            errors.TryAdd("AllowOfflineAccess", "Refresh tokens are only issued to interactive clients.");
        }

        if (isMachineOnly)
        {
            var userScope = client.AllowedScopes.FirstOrDefault(scope =>
                client.IdentityScopeNames.Contains(scope)
                || scope == Scopes.BlogopediaApi
                || scope == Scopes.OfflineAccess);
            if (userScope is not null)
            {
                errors.TryAdd("AllowedScopes", $"Machine clients cannot request the user scope \"{userScope}\".");
            }

            if (client.PostLogoutRedirectUris.Count > 0 || client.AllowedCorsOrigins.Count > 0)
            {
                errors.TryAdd("PostLogoutRedirectUris", "Machine clients do not use logout redirects or CORS origins.");
            }
        }

        if (client.AllowedScopes.Count == 0)
        {
            errors.TryAdd("AllowedScopes", "Choose at least one scope.");
        }

        var unknownScope = client.AllowedScopes.FirstOrDefault(scope =>
            scope != Scopes.OfflineAccess
            && !client.IdentityScopeNames.Contains(scope)
            && !client.ApiScopeNames.Contains(scope));
        if (unknownScope is not null)
        {
            errors.TryAdd("AllowedScopes", $"Scope \"{unknownScope}\" does not exist.");
        }

        if (client.AllowedScopes.Contains(Scopes.OfflineAccess) && !client.AllowOfflineAccess)
        {
            errors.TryAdd("AllowOfflineAccess", "Turn on refresh tokens instead of selecting offline_access directly.");
        }

        ValidateRange(client.AccessTokenLifetime, MinAccessTokenLifetime, MaxAccessTokenLifetime, "AccessTokenLifetime", errors);
        ValidateRange(client.IdentityTokenLifetime, MinIdentityTokenLifetime, MaxIdentityTokenLifetime, "IdentityTokenLifetime", errors);
        ValidateRange(client.AuthorizationCodeLifetime, MinAuthorizationCodeLifetime, MaxAuthorizationCodeLifetime, "AuthorizationCodeLifetime", errors);
        ValidateRange(client.AbsoluteRefreshTokenLifetime, 0, MaxRefreshTokenLifetime, "AbsoluteRefreshTokenLifetime", errors);
        ValidateRange(client.SlidingRefreshTokenLifetime, 0, MaxRefreshTokenLifetime, "SlidingRefreshTokenLifetime", errors);
        if (client.AbsoluteRefreshTokenLifetime > 0 && client.SlidingRefreshTokenLifetime > client.AbsoluteRefreshTokenLifetime)
        {
            errors.TryAdd("SlidingRefreshTokenLifetime", "Sliding lifetime cannot exceed the absolute lifetime.");
        }
    }

    public static bool IsInternalScope(string scope) =>
        scope.EndsWith(InternalScopeSuffix, StringComparison.Ordinal);

    public static bool IsTenant(string? tenant) =>
        tenant is not null && TenantChoices.Contains(tenant);

    public static string? ValidateRedirectUri(string value, bool allowPrivateUseScheme)
    {
        if (value.Contains('*', StringComparison.Ordinal))
        {
            return $"\"{value}\" contains a wildcard. Register exact URIs only.";
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            return $"\"{value}\" is not an absolute URI.";
        }

        if (!string.IsNullOrEmpty(uri.Fragment))
        {
            return $"\"{value}\" must not contain a fragment.";
        }

        if (uri.Scheme == Uri.UriSchemeHttps)
        {
            return null;
        }

        if (uri.Scheme == Uri.UriSchemeHttp)
        {
            return uri.IsLoopback ? null : $"\"{value}\" uses http. Only loopback hosts may use http; use https.";
        }

        if (allowPrivateUseScheme && PrivateUseSchemeRegex().IsMatch(uri.Scheme))
        {
            return null;
        }

        return allowPrivateUseScheme
            ? $"\"{value}\" must use https, loopback http, or a reverse-domain app scheme such as com.blogopedia.mobile."
            : $"\"{value}\" must use https, or http on a loopback host.";
    }

    public static string? ValidateOrigin(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return $"\"{value}\" is not an http or https origin.";
        }

        var origin = uri.GetLeftPart(UriPartial.Authority);
        if (!string.Equals(origin, value.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
        {
            return $"\"{value}\" must be a bare origin such as {origin}.";
        }

        if (uri.Scheme == Uri.UriSchemeHttp && !uri.IsLoopback)
        {
            return $"\"{value}\" uses http. Only loopback hosts may use http.";
        }

        return null;
    }

    public static IReadOnlyList<string> DeriveOrigins(IEnumerable<string> uris) =>
        uris.Select(uri => Uri.TryCreate(uri, UriKind.Absolute, out var parsed)
                && (parsed.Scheme == Uri.UriSchemeHttps || parsed.Scheme == Uri.UriSchemeHttp)
                    ? parsed.GetLeftPart(UriPartial.Authority)
                    : null)
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static void ValidateUris(IReadOnlyList<string> uris, string field, bool allowPrivateUseScheme, IDictionary<string, string> errors)
    {
        foreach (var uri in uris)
        {
            var error = ValidateRedirectUri(uri, allowPrivateUseScheme);
            if (error is not null)
            {
                errors.TryAdd(field, error);
                return;
            }
        }
    }

    private static void ValidateOrigins(IReadOnlyList<string> origins, IDictionary<string, string> errors)
    {
        foreach (var origin in origins)
        {
            var error = ValidateOrigin(origin);
            if (error is not null)
            {
                errors.TryAdd("AllowedCorsOrigins", error);
                return;
            }
        }
    }

    private static void ValidateRange(int value, int min, int max, string field, IDictionary<string, string> errors)
    {
        if (value < min || value > max)
        {
            errors.TryAdd(field, $"Use a value between {min} and {max} seconds.");
        }
    }

    [GeneratedRegex("^[a-z][a-z0-9._:-]{1,199}$")]
    private static partial Regex ResourceNameRegex();

    [GeneratedRegex("^[a-z0-9][a-z0-9._-]{2,99}$")]
    private static partial Regex ClientIdRegex();

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_.:/-]{0,199}$")]
    private static partial Regex ClaimTypeRegex();

    [GeneratedRegex("^[a-z][a-z0-9+-]*(\\.[a-z0-9+-]+)+$")]
    private static partial Regex PrivateUseSchemeRegex();
}

public sealed record ClientShape(
    IReadOnlyList<string> GrantTypes,
    bool RequireClientSecret,
    bool HasSecrets,
    string? Tenant,
    IReadOnlyList<string> AllowedScopes,
    IReadOnlyList<string> RedirectUris,
    IReadOnlyList<string> PostLogoutRedirectUris,
    IReadOnlyList<string> AllowedCorsOrigins,
    bool AllowOfflineAccess,
    bool AllowPrivateUseScheme,
    TokenUsage RefreshTokenUsage,
    int AccessTokenLifetime,
    int IdentityTokenLifetime,
    int AuthorizationCodeLifetime,
    int AbsoluteRefreshTokenLifetime,
    int SlidingRefreshTokenLifetime,
    IReadOnlySet<string> IdentityScopeNames,
    IReadOnlySet<string> ApiScopeNames);
