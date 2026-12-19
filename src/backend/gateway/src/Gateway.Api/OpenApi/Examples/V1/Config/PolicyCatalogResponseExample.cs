using Blogopedia.Hosting;
using Gateway.Api.Contracts.V1.Config;

namespace Gateway.Api.OpenApi.Examples.V1.Config;

public sealed class PolicyCatalogResponseExample : IOpenApiExample<PolicyCatalogResponse>
{
    public PolicyCatalogResponse GetExample() => new()
    {
        AuthorizationPatterns = ["anonymous", "default", "tenant:admin", "tenant:user", "tenant:<tenant>|perm:<permission>"],
        Tenants = ["admin", "user"],
        AdminPermissions = ["gateway-api:manage", "gateway-config:read", "post:publish"],
        UserPermissions = ["post:create-own", "profile:read-own"],
        CorsPolicies = ["spa-origins"],
        RateLimiterPolicies = ["standard", "strict"],
        TimeoutPolicies = ["long", "short", "standard"],
        OutputCachePolicies = ["short", "standard"],
        LoadBalancingPolicies = ["PowerOfTwoChoices", "RoundRobin", "LeastRequests", "Random", "FirstAlphabetical"]
    };
}
