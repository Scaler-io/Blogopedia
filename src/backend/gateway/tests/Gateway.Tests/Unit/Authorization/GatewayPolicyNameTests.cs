using Blogopedia.Contracts.Constants;
using Gateway.Api.Services.Authorization;

namespace Gateway.Tests.Unit.Authorization;

[Trait("Category", "Unit")]
public sealed class GatewayPolicyNameTests
{
    [Fact]
    public void TryParse_ReadsTenantAndPermissions()
    {
        var parsed = GatewayPolicyName.TryParse(
            $"tenant:admin|perm:{Permissions.Admin.GatewayConfigRead}|perm:{Permissions.Admin.GatewayApiManage}",
            out var policy);

        Assert.True(parsed);
        Assert.Equal(Tenants.Admin, policy.Tenant);
        Assert.Equal([Permissions.Admin.GatewayConfigRead, Permissions.Admin.GatewayApiManage], policy.Permissions);
    }

    [Theory]
    [InlineData("tenant:user")]
    [InlineData("perm:comment:write")]
    [InlineData("tenant:user|perm:comment:write")]
    public void TryParse_AcceptsKnownTenantsAndPermissions(string name) =>
        Assert.True(GatewayPolicyName.TryParse(name, out _));

    [Theory]
    [InlineData("")]
    [InlineData("anonymous")]
    [InlineData("DEFAULT")]
    [InlineData("tenant:partner")]
    [InlineData("tenant:admin|tenant:user")]
    [InlineData("perm:does-not-exist")]
    [InlineData("tenant:user|perm:gateway-api:manage")]
    [InlineData("role:Admin")]
    public void TryParse_RejectsBuiltInsUnknownTenantsAndUnknownPermissions(string name) =>
        Assert.False(GatewayPolicyName.TryParse(name, out _));

    [Theory]
    [InlineData(null)]
    [InlineData("anonymous")]
    [InlineData("Default")]
    [InlineData("tenant:admin|perm:gateway-config:read")]
    public void IsValid_AcceptsEmptyBuiltInAndParsablePolicies(string? name) =>
        Assert.True(GatewayPolicyName.IsValid(name));

    [Fact]
    public void IsValid_RejectsUnknownPolicies() =>
        Assert.False(GatewayPolicyName.IsValid("admins-only"));
}
