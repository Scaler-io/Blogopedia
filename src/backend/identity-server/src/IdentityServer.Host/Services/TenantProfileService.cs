using Blogopedia.Contracts.Constants;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.Services;

namespace IdentityServer.Host.Services;

public sealed class TenantProfileService(
    AdminProfileService adminProfile,
    UserProfileService userProfile) : IProfileService
{
    public Task GetProfileDataAsync(ProfileDataRequestContext context, CancellationToken cancellationToken) =>
        IsUserTenant(context.Subject) 
            ? userProfile.GetProfileDataAsync(context, cancellationToken)
            : adminProfile.GetProfileDataAsync(context, cancellationToken);

    public Task IsActiveAsync(IsActiveContext context, CancellationToken cancellationToken) =>
        IsUserTenant(context.Subject)
            ? userProfile.IsActiveAsync(context, cancellationToken)
            : adminProfile.IsActiveAsync(context, cancellationToken);

    private static bool IsUserTenant(System.Security.Claims.ClaimsPrincipal subject) =>
        subject.HasClaim(ClaimNames.Tenant, Tenants.User);
}
