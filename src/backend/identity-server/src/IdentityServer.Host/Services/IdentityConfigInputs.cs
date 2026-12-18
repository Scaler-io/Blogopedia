using System.ComponentModel.DataAnnotations;
using Duende.IdentityServer.Models;

namespace IdentityServer.Host.Services;

public static class IdentityClientTemplates
{
    public const string Spa = "spa";
    public const string Native = "native";
    public const string Web = "web";
    public const string Machine = "machine";

    public static readonly IReadOnlyList<string> All = [Spa, Native, Web, Machine];

    public static bool NeedsSecret(string template) => template is Web or Machine;
}

public static class IdentityGrantTypes
{
    public const string AuthorizationCode = GrantType.AuthorizationCode;
    public const string ClientCredentials = GrantType.ClientCredentials;
    public const string DeviceCode = GrantType.DeviceFlow;

    public static readonly IReadOnlyList<string> Allowed = [AuthorizationCode, ClientCredentials, DeviceCode];

    public static readonly IReadOnlyList<string> Forbidden =
    [
        GrantType.Implicit,
        GrantType.Hybrid,
        GrantType.ResourceOwnerPassword
    ];

    public static string Label(string grantType) => grantType switch
    {
        AuthorizationCode => "Authorization code + PKCE",
        ClientCredentials => "Client credentials",
        DeviceCode => "Device code",
        _ => grantType
    };
}

public sealed class ApiScopeInput
{
    [Required(ErrorMessage = "Enter a scope name.")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? DisplayName { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool Enabled { get; set; } = true;

    public bool Required { get; set; }

    public bool Emphasize { get; set; }

    public bool ShowInDiscoveryDocument { get; set; } = true;

    [StringLength(4000)]
    public string? UserClaims { get; set; }
}

public sealed class ApiResourceInput
{
    [Required(ErrorMessage = "Enter an API resource name.")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? DisplayName { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool Enabled { get; set; } = true;

    public bool ShowInDiscoveryDocument { get; set; } = true;

    public bool RequireResourceIndicator { get; set; }

    public List<string> Scopes { get; set; } = [];

    [StringLength(4000)]
    public string? UserClaims { get; set; }
}

public sealed class IdentityResourceInput
{
    [Required(ErrorMessage = "Enter an identity resource name.")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? DisplayName { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool Enabled { get; set; } = true;

    public bool Required { get; set; }

    public bool Emphasize { get; set; }

    public bool ShowInDiscoveryDocument { get; set; } = true;

    [StringLength(4000)]
    public string? UserClaims { get; set; }
}

public sealed class ClientCreateInput
{
    public string Template { get; set; } = IdentityClientTemplates.Spa;

    [Required(ErrorMessage = "Enter a client id.")]
    [StringLength(200)]
    public string ClientId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a client name.")]
    [StringLength(200)]
    public string ClientName { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public string? Tenant { get; set; }

    [StringLength(8000)]
    public string? RedirectUris { get; set; }

    [StringLength(8000)]
    public string? PostLogoutRedirectUris { get; set; }

    public List<string> AllowedScopes { get; set; } = [];

    public bool AllowOfflineAccess { get; set; }

    [StringLength(200)]
    public string? SecretDescription { get; set; }
}

public sealed class ClientSettingsInput
{
    [Required(ErrorMessage = "Enter a client name.")]
    [StringLength(200)]
    public string ClientName { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool Enabled { get; set; } = true;

    public string? Tenant { get; set; }

    public bool RequireClientSecret { get; set; }

    public List<string> GrantTypes { get; set; } = [];

    public List<string> AllowedScopes { get; set; } = [];

    [StringLength(8000)]
    public string? RedirectUris { get; set; }

    [StringLength(8000)]
    public string? PostLogoutRedirectUris { get; set; }

    [StringLength(4000)]
    public string? AllowedCorsOrigins { get; set; }

    public bool AllowOfflineAccess { get; set; }

    public bool RequireConsent { get; set; }

    public int AccessTokenLifetime { get; set; } = 3600;

    public int IdentityTokenLifetime { get; set; } = 300;

    public int AuthorizationCodeLifetime { get; set; } = 300;

    public int AbsoluteRefreshTokenLifetime { get; set; } = 2592000;

    public int SlidingRefreshTokenLifetime { get; set; } = 1296000;

    public string RefreshTokenUsage { get; set; } = nameof(TokenUsage.OneTimeOnly);

    public string RefreshTokenExpiration { get; set; } = nameof(TokenExpiration.Absolute);

    public string AccessTokenType { get; set; } = nameof(Duende.IdentityServer.Models.AccessTokenType.Jwt);
}

public sealed class ClientSecretInput
{
    [Required(ErrorMessage = "Describe where this secret is used.")]
    [StringLength(200)]
    public string Description { get; set; } = string.Empty;

    public int? ExpiresInDays { get; set; }
}

public sealed record IdentityConfigActor(string AccountId, string CorrelationId);

public sealed class IdentityConfigResult
{
    private IdentityConfigResult(bool succeeded, int? entityId, string? generatedSecret, IReadOnlyDictionary<string, string> errors)
    {
        Succeeded = succeeded;
        EntityId = entityId;
        GeneratedSecret = generatedSecret;
        Errors = errors;
    }

    public bool Succeeded { get; }

    public int? EntityId { get; }

    public string? GeneratedSecret { get; }

    public IReadOnlyDictionary<string, string> Errors { get; }

    public static IdentityConfigResult Ok(int entityId, string? generatedSecret = null) =>
        new(true, entityId, generatedSecret, new Dictionary<string, string>());

    public static IdentityConfigResult Fail(IReadOnlyDictionary<string, string> errors) =>
        new(false, null, null, errors);

    public static IdentityConfigResult Fail(string field, string message) =>
        new(false, null, null, new Dictionary<string, string> { [field] = message });

    public static IdentityConfigResult NotFound() =>
        Fail(string.Empty, "The requested configuration entry no longer exists.");
}

public sealed record IdentityConfigOverview(
    int ClientCount,
    int ApiResourceCount,
    int ApiScopeCount,
    int IdentityResourceCount,
    int ExpiringSecretCount);

public sealed record ApiScopeSummary(
    int Id,
    string Name,
    string? DisplayName,
    bool Enabled,
    bool IsSystem,
    int UserClaimCount,
    int ClientCount);

public sealed record ApiResourceSummary(
    int Id,
    string Name,
    string? DisplayName,
    bool Enabled,
    bool IsSystem,
    IReadOnlyList<string> Scopes);

public sealed record IdentityResourceSummary(
    int Id,
    string Name,
    string? DisplayName,
    bool Enabled,
    bool IsSystem,
    IReadOnlyList<string> UserClaims);

public sealed record ClientSummary(
    int Id,
    string ClientId,
    string? ClientName,
    bool Enabled,
    bool IsSystem,
    bool IsConfidential,
    string? Tenant,
    IReadOnlyList<string> GrantTypes,
    int ScopeCount,
    int SecretCount);

public sealed record ClientSecretSummary(
    int Id,
    string? Description,
    DateTime Created,
    DateTime? Expiration)
{
    public bool IsExpired => Expiration is { } expiration && expiration <= DateTime.UtcNow;
}

public sealed record ClientDetail(
    int Id,
    string ClientId,
    bool IsSystem,
    ClientSettingsInput Settings,
    IReadOnlyList<ClientSecretSummary> Secrets,
    DateTime Created,
    DateTime? Updated);

public sealed record ScopeChoices(
    IReadOnlyList<string> IdentityScopes,
    IReadOnlyList<string> ApiScopes);

public sealed record EntityDetail<TInput>(
    int Id,
    bool IsSystem,
    TInput Input,
    IReadOnlyList<string> UsedBy);
