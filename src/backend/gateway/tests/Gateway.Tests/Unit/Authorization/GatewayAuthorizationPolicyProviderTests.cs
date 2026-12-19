using Blogopedia.Contracts.Constants;
using Gateway.Api.Services.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.Options;

namespace Gateway.Tests.Unit.Authorization;

[Trait("Category", "Unit")]
public sealed class GatewayAuthorizationPolicyProviderTests
{
    private readonly GatewayAuthorizationPolicyProvider _provider = new(Options.Create(new AuthorizationOptions()));

    [Theory]
    [InlineData("default")]
    [InlineData("Default")]
    [InlineData("anonymous")]
    public async Task GetPolicyAsync_LeavesYarpReservedNamesUnregistered(string name) =>
        Assert.Null(await _provider.GetPolicyAsync(name));

    [Fact]
    public async Task GetDefaultPolicyAsync_RequiresAUserTokenWithASubject()
    {
        var policy = await _provider.GetDefaultPolicyAsync();

        Assert.Contains(policy.Requirements, requirement => requirement is DenyAnonymousAuthorizationRequirement);
        Assert.Contains(ClaimRequirements(policy), claim => claim.ClaimType == ClaimNames.Subject);
    }

    [Fact]
    public async Task GetPolicyAsync_BuildsTenantAndPermissionRequirements()
    {
        var policy = await _provider.GetPolicyAsync($"tenant:admin|perm:{Permissions.Admin.GatewayApiManage}");

        Assert.NotNull(policy);
        var claims = ClaimRequirements(policy).ToList();
        Assert.Contains(claims, claim => claim.ClaimType == ClaimNames.Subject);
        Assert.Contains(claims, claim => claim.ClaimType == ClaimNames.Tenant && claim.AllowedValues!.Single() == Tenants.Admin);
        Assert.Contains(claims, claim => claim.ClaimType == ClaimNames.Permission && claim.AllowedValues!.Single() == Permissions.Admin.GatewayApiManage);
    }

    [Fact]
    public async Task GetPolicyAsync_ReusesBuiltPolicies()
    {
        var first = await _provider.GetPolicyAsync("tenant:user");
        var second = await _provider.GetPolicyAsync("TENANT:user");

        Assert.Same(first, second);
    }

    [Fact]
    public async Task GetPolicyAsync_ReturnsNullForUnknownNames() =>
        Assert.Null(await _provider.GetPolicyAsync("admins-only"));

    private static IEnumerable<ClaimsAuthorizationRequirement> ClaimRequirements(AuthorizationPolicy policy) =>
        policy.Requirements.OfType<ClaimsAuthorizationRequirement>();
}
