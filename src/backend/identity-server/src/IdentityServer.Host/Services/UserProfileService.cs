using System.Security.Claims;
using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using Duende.IdentityServer.Extensions;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.Services;
using IdentityServer.Host.Data;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Telemetry;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Host.Services;

public sealed class UserProfileService(
    UserManager<UserUser> userManager,
    UserIdentityDbContext dbContext,
    Serilog.ILogger logger) : IProfileService
{
    public async Task GetProfileDataAsync(ProfileDataRequestContext context, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            using var activity = IdentityTelemetry.Source.StartActivity("user.profile");
            var user = await userManager.FindByIdAsync(context.Subject.GetSubjectId());
            if (user is null || !user.IsActive)
            {
                logger.Here().Warning("User profile skipped because account {AccountId} is missing or inactive", context.Subject.GetSubjectId());
                return;
            }

            var claims = await BuildClaimsAsync(user, cancellationToken);
            context.AddRequestedClaims(claims);
            foreach (var claim in claims.Where(claim => claim.Type is ClaimNames.Role or ClaimNames.Permission or ClaimNames.Tenant))
            {
                if (!context.IssuedClaims.Any(issued => issued.Type == claim.Type && issued.Value == claim.Value))
                {
                    context.IssuedClaims.Add(claim);
                }
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task IsActiveAsync(IsActiveContext context, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await userManager.FindByIdAsync(context.Subject.GetSubjectId());
            var lockedOut = user is not null && await userManager.IsLockedOutAsync(user);
            context.IsActive = user is { IsActive: true } && !lockedOut;
            if (!context.IsActive)
            {
                logger.Here().Warning(
                    "User token rejected for {AccountId}. Status={AccountStatus} LockedOut={LockedOut}",
                    context.Subject.GetSubjectId(),
                    user?.AccountStatus,
                    lockedOut);
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IReadOnlyList<Claim>> BuildClaimsAsync(UserUser user, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var roles = await userManager.GetRolesAsync(user);
            var roleIds = await dbContext.Roles
                .Where(role => roles.Contains(role.Name!))
                .Select(role => role.Id)
                .ToListAsync(cancellationToken);
            var permissions = await dbContext.RolePermissions
                .Where(map => roleIds.Contains(map.RoleId))
                .Select(map => map.Permission.Name)
                .Distinct()
                .ToListAsync(cancellationToken);

            var claims = new List<Claim>
            {
                new(ClaimNames.Subject, user.Id),
                new(ClaimNames.Tenant, Tenants.User),
                new(ClaimNames.Email, user.Email ?? string.Empty),
                new(ClaimNames.Name, string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName ?? user.Email ?? user.Id : user.DisplayName)
            };

            claims.AddRange(roles.Select(role => new Claim(ClaimNames.Role, role)));
            claims.AddRange(permissions.Select(permission => new Claim(ClaimNames.Permission, permission)));
            return claims;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<string[]> GetPermissionsAsync(UserUser user, CancellationToken cancellationToken)
    {
        var claims = await BuildClaimsAsync(user, cancellationToken);
        return claims.Where(claim => claim.Type == ClaimNames.Permission).Select(claim => claim.Value).ToArray();
    }
}
