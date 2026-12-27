using Blogopedia.Contracts.Constants;
using Blogopedia.Hosting;

namespace Blogopedia.Shared.Tests.Unit.Authentication;

[Trait("Category", "Unit")]
public sealed class InternalApiPolicyNameTests
{
    [Fact]
    public void TryParse_ReadsScopeAndClients()
    {
        var parsed = InternalApiPolicyName.TryParse(
            $"scope:{Scopes.IdentityInternal}|client:{Clients.IdentityServer}|client:{Clients.SearchIndexer}",
            out var policy);

        Assert.True(parsed);
        Assert.Equal(Scopes.IdentityInternal, policy.Scope);
        Assert.Equal([Clients.IdentityServer, Clients.SearchIndexer], policy.ClientIds);
    }

    [Theory]
    [InlineData("machine")]
    [InlineData("scope:content.internal")]
    [InlineData("scope:media.internal|client:svc-identity-server")]
    [InlineData("client:svc-content")]
    public void TryParse_AcceptsMachineScopeAndClientPolicies(string name) =>
        Assert.True(InternalApiPolicyName.TryParse(name, out _));

    [Theory]
    [InlineData("")]
    [InlineData("scope:blogopedia.api")]
    [InlineData("scope:content.internal|scope:media.internal")]
    [InlineData("client:blogopedia-admin-spa")]
    [InlineData("client:unknown-client")]
    [InlineData("tenant:user")]
    public void TryParse_RejectsUserPoliciesAndUnknownMachineValues(string name) =>
        Assert.False(InternalApiPolicyName.TryParse(name, out _));

    [Fact]
    public void For_BuildsScopeAndClientPolicyName() =>
        Assert.Equal(
            "scope:media.internal|client:svc-identity-server",
            InternalApiPolicyName.For(Scopes.MediaInternal, Clients.IdentityServer));
}
