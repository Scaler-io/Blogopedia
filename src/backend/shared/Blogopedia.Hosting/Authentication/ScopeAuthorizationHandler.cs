using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.Authorization;

namespace Blogopedia.Hosting;

public sealed class ScopeAuthorizationHandler : AuthorizationHandler<ScopeAuthorizationRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ScopeAuthorizationRequirement requirement)
    {
        if (HasScope(context.User, requirement.Scope))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }

    internal static bool HasScope(System.Security.Claims.ClaimsPrincipal user, string scope)
    {
        foreach (var claim in user.FindAll(ClaimNames.Scope))
        {
            if (claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Contains(scope, StringComparer.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
