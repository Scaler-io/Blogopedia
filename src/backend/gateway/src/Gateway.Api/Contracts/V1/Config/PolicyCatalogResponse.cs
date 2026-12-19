namespace Gateway.Api.Contracts.V1.Config;

public sealed class PolicyCatalogResponse
{
    public List<string> AuthorizationPatterns { get; set; } = [];

    public List<string> Tenants { get; set; } = [];

    public List<string> AdminPermissions { get; set; } = [];

    public List<string> UserPermissions { get; set; } = [];

    public List<string> CorsPolicies { get; set; } = [];

    public List<string> RateLimiterPolicies { get; set; } = [];

    public List<string> TimeoutPolicies { get; set; } = [];

    public List<string> OutputCachePolicies { get; set; } = [];

    public List<string> LoadBalancingPolicies { get; set; } = [];
}
