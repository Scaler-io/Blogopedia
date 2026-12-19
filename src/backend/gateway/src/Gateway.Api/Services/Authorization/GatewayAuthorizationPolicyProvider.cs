using System.Collections.Concurrent;
using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Gateway.Api.Services.Authorization;

public sealed class GatewayAuthorizationPolicyProvider(IOptions<AuthorizationOptions> options) : IAuthorizationPolicyProvider
{
    private static readonly AuthorizationPolicy UserTokenPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireClaim(ClaimNames.Subject)
        .Build();

    private readonly DefaultAuthorizationPolicyProvider _fallback = new(options);
    private readonly ConcurrentDictionary<string, AuthorizationPolicy> _policies = new(StringComparer.OrdinalIgnoreCase);

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => Task.FromResult(UserTokenPolicy);

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _fallback.GetFallbackPolicyAsync();

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        // YARP reserves "default" and "anonymous" and rejects routes when a named policy shadows them.
        // It resolves "default" through GetDefaultPolicyAsync instead.
        if (GatewayPolicyName.IsBuiltIn(policyName))
        {
            return Task.FromResult<AuthorizationPolicy?>(null);
        }

        if (_policies.TryGetValue(policyName, out var cached))
        {
            return Task.FromResult<AuthorizationPolicy?>(cached);
        }

        if (!GatewayPolicyName.TryParse(policyName, out var parsed))
        {
            return _fallback.GetPolicyAsync(policyName);
        }

        return Task.FromResult<AuthorizationPolicy?>(_policies.GetOrAdd(policyName, _ => Build(parsed)));
    }

    private static AuthorizationPolicy Build(GatewayPolicyName policy)
    {
        var builder = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireClaim(ClaimNames.Subject);

        if (policy.Tenant is not null)
        {
            builder.RequireClaim(ClaimNames.Tenant, policy.Tenant);
        }

        foreach (var permission in policy.Permissions)
        {
            builder.RequireClaim(ClaimNames.Permission, permission);
        }

        return builder.Build();
    }
}
