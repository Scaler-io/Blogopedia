using Blogopedia.Contracts.Constants;

namespace Gateway.Api.Configuration;

public static class GatewayAuthorizationPolicies
{
    public const string ConfigRead = "tenant:" + Tenants.Admin + "|perm:" + Permissions.Admin.GatewayConfigRead;
    public const string ApiManage = "tenant:" + Tenants.Admin + "|perm:" + Permissions.Admin.GatewayApiManage;
    public const string SubscriptionManage = "tenant:" + Tenants.Admin + "|perm:" + Permissions.Admin.GatewaySubscriptionManage;
}
