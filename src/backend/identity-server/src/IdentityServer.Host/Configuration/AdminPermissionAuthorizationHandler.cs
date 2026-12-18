using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using IdentityServer.Host.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Host.Configuration;

public sealed class AdminPermissionAuthorizationHandler(
    AdminIdentityDbContext dbContext,
    Serilog.ILogger logger) : AuthorizationHandler<AdminPermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AdminPermissionRequirement requirement)
    {
        logger.Here().MethodEntered();
        try
        {
            if (context.User.Identity?.IsAuthenticated != true
                || !context.User.HasClaim(ClaimNames.Tenant, Tenants.Admin))
            {
                return;
            }

            var subjectId = context.User.FindFirst(ClaimNames.Subject)?.Value;
            if (string.IsNullOrWhiteSpace(subjectId))
            {
                return;
            }

            var isActive = await dbContext.Users.AnyAsync(user => user.Id == subjectId && user.IsActive);
            var granted = isActive && await dbContext.UserRoles
                .Where(userRole => userRole.UserId == subjectId)
                .Join(
                    dbContext.RolePermissions,
                    userRole => userRole.RoleId,
                    map => map.RoleId,
                    (_, map) => map.Permission.Name)
                .AnyAsync(name => name == requirement.Permission);

            if (granted)
            {
                context.Succeed(requirement);
                return;
            }

            logger.Here().Information(
                "Admin permission {Permission} denied for {AccountId}",
                requirement.Permission,
                subjectId);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
