namespace IdentityServer.Host.Configuration;

public sealed class IdentityClientOptions
{
    public const string SectionName = "IdentityClients";

    public string MachineClientSecret { get; set; } = "blogopedia-local-content-secret";

    public string[] AdminSpaRedirectUris { get; set; } =
    [
        "http://localhost:4200/auth/callback",
        "http://localhost:4300/auth/callback"
    ];

    public string[] AdminSpaPostLogoutRedirectUris { get; set; } =
    [
        "http://localhost:4200",
        "http://localhost:4300"
    ];

    public string[] UserSpaRedirectUris { get; set; } =
    [
        "http://localhost:4201/auth/callback",
        "http://localhost:4301/auth/callback"
    ];

    public string[] UserSpaPostLogoutRedirectUris { get; set; } =
    [
        "http://localhost:4201",
        "http://localhost:4301"
    ];
}
