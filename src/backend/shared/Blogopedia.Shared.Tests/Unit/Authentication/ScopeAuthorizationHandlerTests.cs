using System.Security.Claims;
using Blogopedia.Contracts.Constants;
using Blogopedia.Hosting;
using Microsoft.AspNetCore.Authorization;

namespace Blogopedia.Shared.Tests.Unit.Authentication;

[Trait("Category", "Unit")]
public sealed class ScopeAuthorizationHandlerTests
{
    [Fact]
    public async Task SucceedsWhenTheMachineTokenHasTheRequiredScope()
    {
        var user = Principal(new Claim(ClaimNames.ClientId, Clients.Content), new Claim(ClaimNames.Scope, "content.internal identity.internal"));
        var context = await AuthorizeAsync(user, Scopes.ContentInternal);

        Assert.True(context.HasSucceeded);
    }

    [Fact]
    public async Task FailsWhenTheRequiredScopeIsMissing()
    {
        var user = Principal(new Claim(ClaimNames.ClientId, Clients.Content), new Claim(ClaimNames.Scope, Scopes.IdentityInternal));
        var context = await AuthorizeAsync(user, Scopes.ContentInternal);

        Assert.False(context.HasSucceeded);
    }

    private static ClaimsPrincipal Principal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, authenticationType: "Bearer"));

    private static async Task<AuthorizationHandlerContext> AuthorizeAsync(ClaimsPrincipal user, string scope)
    {
        var requirement = new ScopeAuthorizationRequirement(scope);
        var context = new AuthorizationHandlerContext([requirement], user, resource: null);
        await new ScopeAuthorizationHandler().HandleAsync(context);
        return context;
    }
}
