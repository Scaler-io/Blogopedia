namespace IdentityServer.Host.Configuration;

public static class AdminAuthorizationPolicies
{
    public const string AdminTenant = "AdminTenant";
    public const string IdentityConfigRead = "IdentityConfigRead";
    public const string IdentityResourceManage = "IdentityResourceManage";
    public const string IdentityClientManage = "IdentityClientManage";
    public const string IdentitySecretManage = "IdentitySecretManage";
}
