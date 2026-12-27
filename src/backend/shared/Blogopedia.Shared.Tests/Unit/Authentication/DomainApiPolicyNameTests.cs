using Blogopedia.Contracts.Constants;
using Blogopedia.Hosting;

namespace Blogopedia.Shared.Tests.Unit.Authentication;

[Trait("Category", "Unit")]
public sealed class DomainApiPolicyNameTests
{
    [Fact]
    public void TryParse_ReadsTenantAndPermissions()
    {
        var parsed = DomainApiPolicyName.TryParse(
            $"tenant:admin|perm:{Permissions.Admin.PostReview}|perm:{Permissions.Admin.PostPublish}",
            out var policy);

        Assert.True(parsed);
        Assert.Equal(Tenants.Admin, policy.Tenant);
        Assert.Equal([Permissions.Admin.PostReview, Permissions.Admin.PostPublish], policy.Permissions);
    }

    [Theory]
    [InlineData("tenant:user")]
    [InlineData("perm:comment:write")]
    [InlineData("tenant:user|perm:comment:write")]
    public void TryParse_AcceptsKnownTenantsAndPermissions(string name) =>
        Assert.True(DomainApiPolicyName.TryParse(name, out _));

    [Theory]
    [InlineData("")]
    [InlineData("tenant:partner")]
    [InlineData("tenant:admin|tenant:user")]
    [InlineData("perm:does-not-exist")]
    [InlineData("tenant:user|perm:gateway-api:manage")]
    [InlineData("role:Admin")]
    [InlineData("scope:content.internal")]
    public void TryParse_RejectsUnknownTenantsPermissionsAndMachinePolicies(string name) =>
        Assert.False(DomainApiPolicyName.TryParse(name, out _));
}
