using System.Collections.Concurrent;
using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Blogopedia.Hosting;

public sealed class DomainApiAuthorizationPolicyProvider(IOptions<AuthorizationOptions> options) : IAuthorizationPolicyProvider
{
    private static readonly AuthorizationPolicy UserTokenPolicy = new AuthorizationPolicyBuilder()
        .AddAuthenticationSchemes(BlogopediaAuthenticationSchemes.User)
        .RequireAuthenticatedUser()
        .RequireClaim(ClaimNames.Subject)
        .Build();

    private readonly DefaultAuthorizationPolicyProvider _fallback = new(options);
    private readonly ConcurrentDictionary<string, AuthorizationPolicy> _policies = new(StringComparer.OrdinalIgnoreCase);

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => Task.FromResult(UserTokenPolicy);

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _fallback.GetFallbackPolicyAsync();

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (_policies.TryGetValue(policyName, out var cached))
        {
            return Task.FromResult<AuthorizationPolicy?>(cached);
        }

        if (DomainApiPolicyName.TryParse(policyName, out var userPolicy))
        {
            return Task.FromResult<AuthorizationPolicy?>(_policies.GetOrAdd(policyName, _ => BuildUser(userPolicy)));
        }

        if (InternalApiPolicyName.TryParse(policyName, out var machinePolicy))
        {
            return Task.FromResult<AuthorizationPolicy?>(_policies.GetOrAdd(policyName, _ => BuildMachine(machinePolicy)));
        }

        return _fallback.GetPolicyAsync(policyName);
    }

    private static AuthorizationPolicy BuildUser(DomainApiPolicyName policy)
    {
        var builder = new AuthorizationPolicyBuilder()
            .AddAuthenticationSchemes(BlogopediaAuthenticationSchemes.User)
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

    private static AuthorizationPolicy BuildMachine(InternalApiPolicyName policy)
    {
        var builder = new AuthorizationPolicyBuilder()
            .AddAuthenticationSchemes(BlogopediaAuthenticationSchemes.Machine)
            .RequireAuthenticatedUser()
            .RequireClaim(ClaimNames.ClientId)
            .RequireAssertion(context => context.User.FindFirst(ClaimNames.Subject) is null);

        if (policy.ClientIds.Count > 0)
        {
            builder.RequireClaim(ClaimNames.ClientId, policy.ClientIds.ToArray());
        }

        if (policy.Scope is not null)
        {
            builder.AddRequirements(new ScopeAuthorizationRequirement(policy.Scope));
        }

        return builder.Build();
    }
}
