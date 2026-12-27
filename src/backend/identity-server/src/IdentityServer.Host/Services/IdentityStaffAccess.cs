using Blogopedia.Contracts.Constants;

namespace IdentityServer.Host.Services;

/// <summary>Staff Identity pages stay on the admin tenant.</summary>
public static class IdentityStaffAccess
{
    public static bool IsStaff(System.Security.Claims.ClaimsPrincipal? user) =>
        user?.Identity?.IsAuthenticated == true
        && user.HasClaim(ClaimNames.Tenant, Tenants.Admin);

    public static bool IsUserTenant(System.Security.Claims.ClaimsPrincipal? user) =>
        user?.Identity?.IsAuthenticated == true
        && user.HasClaim(ClaimNames.Tenant, Tenants.User);
}
