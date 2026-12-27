using System.Security.Claims;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using Duende.IdentityServer;
using Duende.IdentityServer.Extensions;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Telemetry;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace IdentityServer.Host.Services;

public sealed class AdminSignInService(
    UserManager<AdminUser> userManager,
    SignInManager<AdminUser> signInManager,
    AdminProfileService profileService,
    IIdentityEmailEventPublisher emailEvents,
    Serilog.ILogger logger)
{
    public async Task<AdminPasswordResult> CheckPasswordAsync(string userName, string password, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            using var activity = IdentityTelemetry.Source.StartActivity("admin.login.password");
            var user = await FindUserAsync(userName);
            if (user is null)
            {
                logger.Here().Information("Admin login failed for {UserName} because {Reason}", userName, "unknown-account");
                return AdminPasswordResult.Failed("Invalid username or password");
            }

            if (!user.IsActive)
            {
                logger.Here().Information("Admin login failed for {AccountId} because {Reason}", user.Id, "inactive");
                return AdminPasswordResult.Failed("Invalid username or password");
            }

            var result = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
            if (result.IsLockedOut)
            {
                logger.Here().Warning("Admin login locked out for {AccountId}", user.Id);
                return AdminPasswordResult.Failed("Invalid username or password");
            }

            if (!result.Succeeded)
            {
                logger.Here().Information("Admin login failed for {AccountId} because {Reason}", user.Id, "invalid-credentials");
                return AdminPasswordResult.Failed("Invalid username or password");
            }

            if (!user.TwoFactorEnabled)
            {
                logger.Here().Information("Admin password accepted for {AccountId}. Two-factor is disabled", user.Id);
                return AdminPasswordResult.DirectSignIn(user);
            }

            await BeginTwoFactorChallengeAsync(user);
            logger.Here().Information("Admin password accepted for {AccountId}. Two-factor challenge started", user.Id);
            return AdminPasswordResult.RequiresTwoFactor(user);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task CompleteSignInAsync(HttpContext httpContext, AdminUser user, bool rememberLogin, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            using var activity = IdentityTelemetry.Source.StartActivity("admin.login.complete");
            await SignInPrincipalAsync(httpContext, user, rememberLogin, updateLastLogin: true, cancellationToken);
            logger.Here().Information("Admin login completed for {AccountId} with tenant {Tenant}", user.Id, Tenants.Admin);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task RefreshSecuritySessionAsync(
        HttpContext httpContext,
        AdminUser user,
        string securityChange,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await userManager.UpdateSecurityStampAsync(user);
            var authResult = await httpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
            var rememberLogin = authResult.Properties?.IsPersistent == true;
            await SignInPrincipalAsync(httpContext, user, rememberLogin, updateLastLogin: false, cancellationToken);

            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                await emailEvents.PublishAsync(
                    new AdminAccountSecurityChanged
                    {
                        EventId = Guid.NewGuid(),
                        OccurredAt = DateTimeOffset.UtcNow,
                        CorrelationId = httpContext.TraceIdentifier,
                        AccountId = user.Id,
                        Tenant = Tenants.Admin,
                        Change = securityChange,
                        Email = user.Email,
                        DisplayName = string.IsNullOrWhiteSpace(user.DisplayName)
                            ? user.UserName ?? user.Email
                            : user.DisplayName
                    },
                    cancellationToken);
            }

            logger.Here().Information(
                "Refreshed admin security session for {AccountId} after {SecurityChange}",
                user.Id,
                securityChange);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<AdminUser?> GetAuthenticatedAdminAsync(ClaimsPrincipal principal)
    {
        logger.Here().MethodEntered();
        try
        {
            if (principal.Identity?.IsAuthenticated != true
                || !principal.HasClaim(ClaimNames.Tenant, Tenants.Admin))
            {
                return null;
            }

            var subjectId = principal.GetSubjectId();
            if (string.IsNullOrWhiteSpace(subjectId))
            {
                return null;
            }

            var user = await userManager.FindByIdAsync(subjectId);
            return user is { IsActive: true } ? user : null;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<AdminUser?> FindUserAsync(string userName)
    {
        logger.Here().MethodEntered();
        try
        {
            return await userManager.FindByNameAsync(userName)
                ?? await userManager.FindByEmailAsync(userName);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task SignInPrincipalAsync(
        HttpContext httpContext,
        AdminUser user,
        bool rememberLogin,
        bool updateLastLogin,
        CancellationToken cancellationToken)
    {
        var claims = await profileService.BuildClaimsAsync(user, cancellationToken);
        var identityUser = new IdentityServerUser(user.Id)
        {
            DisplayName = string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName : user.DisplayName,
            IdentityProvider = IdentityServerConstants.LocalIdentityProvider,
            AdditionalClaims = claims
                .Where(claim => claim.Type is not ClaimNames.Subject)
                .ToArray()
        };

        var properties = new AuthenticationProperties
        {
            IsPersistent = rememberLogin,
            ExpiresUtc = rememberLogin ? DateTimeOffset.UtcNow.AddDays(14) : null
        };

        await httpContext.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
        await httpContext.SignInAsync(identityUser, properties);

        if (updateLastLogin)
        {
            user.LastLoginAt = DateTimeOffset.UtcNow;
            await userManager.UpdateAsync(user);
        }
    }

    private async Task BeginTwoFactorChallengeAsync(AdminUser user)
    {
        logger.Here().MethodEntered();
        try
        {
            var identity = new ClaimsIdentity(IdentityConstants.TwoFactorUserIdScheme);
            identity.AddClaim(new Claim(ClaimTypes.Name, user.Id));
            await signInManager.Context.SignInAsync(
                IdentityConstants.TwoFactorUserIdScheme,
                new ClaimsPrincipal(identity));
            logger.Here().Information("Admin 2FA challenge started for {AccountId}", user.Id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}

public sealed record AdminPasswordResult(bool Succeeded, bool NeedsTwoFactor, AdminUser? User, string? Error)
{
    public static AdminPasswordResult Failed(string error) => new(false, false, null, error);

    public static AdminPasswordResult RequiresTwoFactor(AdminUser user) => new(true, true, user, null);

    public static AdminPasswordResult DirectSignIn(AdminUser user) => new(true, false, user, null);
}
