using Blogopedia.Contracts.Constants;
using Blogopedia.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Blogopedia.Shared.Tests.Unit.Authentication;

[Trait("Category", "Unit")]
public sealed class DomainApiAuthorizationPolicyProviderTests
{
    private readonly DomainApiAuthorizationPolicyProvider _provider = new(Options.Create(new AuthorizationOptions()));

    [Fact]
    public async Task GetDefaultPolicyAsync_RequiresAUserTokenWithASubject()
    {
        var policy = await _provider.GetDefaultPolicyAsync();

        Assert.Contains(BlogopediaAuthenticationSchemes.User, policy.AuthenticationSchemes);
        Assert.Contains(policy.Requirements, requirement => requirement is DenyAnonymousAuthorizationRequirement);
        Assert.Contains(ClaimRequirements(policy), claim => claim.ClaimType == ClaimNames.Subject);
    }

    [Fact]
    public async Task GetPolicyAsync_BuildsTenantAndPermissionRequirements()
    {
        var policy = await _provider.GetPolicyAsync($"tenant:admin|perm:{Permissions.Admin.PostReview}");

        Assert.NotNull(policy);
        Assert.Contains(BlogopediaAuthenticationSchemes.User, policy.AuthenticationSchemes);
        var claims = ClaimRequirements(policy).ToList();
        Assert.Contains(claims, claim => claim.ClaimType == ClaimNames.Subject);
        Assert.Contains(claims, claim => claim.ClaimType == ClaimNames.Tenant && claim.AllowedValues!.Single() == Tenants.Admin);
        Assert.Contains(claims, claim => claim.ClaimType == ClaimNames.Permission && claim.AllowedValues!.Single() == Permissions.Admin.PostReview);
    }

    [Fact]
    public async Task GetPolicyAsync_BuildsMachineScopeAndClientRequirements()
    {
        var policy = await _provider.GetPolicyAsync(
            InternalApiPolicyName.For(Scopes.MediaInternal, Clients.IdentityServer));

        Assert.NotNull(policy);
        Assert.Contains(BlogopediaAuthenticationSchemes.Machine, policy.AuthenticationSchemes);
        var claims = ClaimRequirements(policy).ToList();
        Assert.Contains(claims, claim => claim.ClaimType == ClaimNames.ClientId);
        Assert.Contains(
            claims,
            claim => claim.ClaimType == ClaimNames.ClientId
                && claim.AllowedValues is not null
                && claim.AllowedValues.Single() == Clients.IdentityServer);
        Assert.Contains(policy.Requirements, requirement => requirement is ScopeAuthorizationRequirement scope && scope.Scope == Scopes.MediaInternal);
        Assert.DoesNotContain(ClaimRequirements(policy), claim => claim.ClaimType == ClaimNames.Subject);
    }

    [Fact]
    public async Task UserPrincipal_FailsMachinePolicy_AndMachinePrincipalFailsDefaultPolicy()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationPolicyProvider, DomainApiAuthorizationPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, ScopeAuthorizationHandler>();
        await using var provider = services.BuildServiceProvider();
        var authorization = provider.GetRequiredService<Microsoft.AspNetCore.Authorization.IAuthorizationService>();

        var user = Principal(
            new System.Security.Claims.Claim(ClaimNames.Subject, "user-1"),
            new System.Security.Claims.Claim(ClaimNames.Tenant, Tenants.User),
            new System.Security.Claims.Claim(ClaimNames.ClientId, Clients.UserSpa));
        var machine = Principal(
            new System.Security.Claims.Claim(ClaimNames.ClientId, Clients.IdentityServer),
            new System.Security.Claims.Claim(ClaimNames.Scope, Scopes.MediaInternal));

        var userOnMachine = await authorization.AuthorizeAsync(
            user,
            resource: null,
            InternalApiPolicyName.For(Scopes.MediaInternal, Clients.IdentityServer));
        var defaultPolicy = await _provider.GetDefaultPolicyAsync();
        var machineOnDefault = await authorization.AuthorizeAsync(machine, defaultPolicy);
        var machineOnMachine = await authorization.AuthorizeAsync(
            machine,
            resource: null,
            InternalApiPolicyName.For(Scopes.MediaInternal, Clients.IdentityServer));

        Assert.False(userOnMachine.Succeeded);
        Assert.False(machineOnDefault.Succeeded);
        Assert.True(machineOnMachine.Succeeded);
    }

    [Fact]
    public async Task GetPolicyAsync_ReusesBuiltPolicies()
    {
        var first = await _provider.GetPolicyAsync("tenant:user");
        var second = await _provider.GetPolicyAsync("TENANT:user");

        Assert.Same(first, second);
    }

    private static IEnumerable<ClaimsAuthorizationRequirement> ClaimRequirements(AuthorizationPolicy policy) =>
        policy.Requirements.OfType<ClaimsAuthorizationRequirement>();

    private static System.Security.Claims.ClaimsPrincipal Principal(params System.Security.Claims.Claim[] claims) =>
        new(new System.Security.Claims.ClaimsIdentity(claims, authenticationType: "Bearer"));
}
