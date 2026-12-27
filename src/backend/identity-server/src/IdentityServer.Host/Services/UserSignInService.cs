using System.Security.Claims;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using Duende.IdentityServer;
using Duende.IdentityServer.Extensions;
using Duende.IdentityServer.Services;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Telemetry;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace IdentityServer.Host.Services;

public sealed class UserSignInService(
    UserManager<UserUser> userManager,
    SignInManager<UserUser> signInManager,
    UserProfileService profileService,
    IIdentityEmailEventPublisher emailEvents,
    IIdentityServerInteractionService interaction,
    Serilog.ILogger logger)
{
    public async Task<UserPasswordResult> CheckPasswordAsync(string email, string password, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            using var activity = IdentityTelemetry.Source.StartActivity("user.login.password");
            var user = await userManager.FindByEmailAsync(email) ?? await userManager.FindByNameAsync(email);
            if (user is null)
            {
                logger.Here().Information("User login failed because {Reason}", "unknown-account");
                return UserPasswordResult.Failed("Invalid email or password");
            }

            var result = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
            if (result.IsLockedOut || !result.Succeeded)
            {
                logger.Here().Information("User login failed for {AccountId} because {Reason}", user.Id, result.IsLockedOut ? "locked-out" : "invalid-credentials");
                return UserPasswordResult.Failed("Invalid email or password");
            }

            if (!user.IsActive)
            {
                logger.Here().Information("User login refused for {AccountId} with status {AccountStatus}", user.Id, user.AccountStatus);
                return UserPasswordResult.InactiveAccount(user, StatusMessage(user.AccountStatus));
            }

            logger.Here().Information("User password accepted for {AccountId}", user.Id);
            return UserPasswordResult.DirectSignIn(user);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task CompleteSignInAsync(
        HttpContext httpContext,
        UserUser user,
        bool rememberLogin,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            using var activity = IdentityTelemetry.Source.StartActivity("user.login.complete");
            await SignInPrincipalAsync(httpContext, user, rememberLogin, updateLastLogin: true, cancellationToken);

            var clientId = string.Empty;
            if (!string.IsNullOrWhiteSpace(returnUrl))
            {
                var authorization = await interaction.GetAuthorizationContextAsync(returnUrl, cancellationToken);
                clientId = authorization?.Client?.ClientId ?? string.Empty;
            }

            await emailEvents.PublishAsync(
                new AccountLoggedIn
                {
                    EventId = Guid.NewGuid(),
                    OccurredAt = DateTimeOffset.UtcNow,
                    CorrelationId = httpContext.TraceIdentifier,
                    UserId = user.Id,
                    Tenant = Tenants.User,
                    ClientId = clientId
                },
                cancellationToken);

            logger.Here().Information("User login completed for {AccountId} with tenant {Tenant}", user.Id, Tenants.User);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task RefreshSecuritySessionAsync(HttpContext httpContext, UserUser user, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await userManager.UpdateSecurityStampAsync(user);
            var authResult = await httpContext.AuthenticateAsync(IdentityAuthenticationSchemes.User);
            var rememberLogin = authResult.Properties?.IsPersistent == true;
            await SignInPrincipalAsync(httpContext, user, rememberLogin, updateLastLogin: false, cancellationToken);
            logger.Here().Information("Refreshed user security session for {AccountId}", user.Id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<UserUser?> GetAuthenticatedUserAsync(ClaimsPrincipal principal)
    {
        logger.Here().MethodEntered();
        try
        {
            if (principal.Identity?.IsAuthenticated != true
                || !principal.HasClaim(ClaimNames.Tenant, Tenants.User))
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

    public static string StatusMessage(string accountStatus) => accountStatus switch
    {
        AccountStatuses.PendingEmailConfirmation => "Confirm your email before signing in. You can resend the confirmation message.",
        AccountStatuses.PendingApproval => "This Author account is awaiting review.",
        AccountStatuses.Rejected => "Your author application was not approved.",
        AccountStatuses.Deactivated => "This account is deactivated.",
        _ => "This account cannot sign in yet."
    };

    private async Task SignInPrincipalAsync(
        HttpContext httpContext,
        UserUser user,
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

        await httpContext.SignInAsync(IdentityAuthenticationSchemes.User, identityUser.CreatePrincipal(), properties);

        if (updateLastLogin)
        {
            user.LastLoginAt = DateTimeOffset.UtcNow;
            await userManager.UpdateAsync(user);
        }
    }
}

public sealed record UserPasswordResult(bool Succeeded, UserUser? User, string? Error, bool Inactive)
{
    public static UserPasswordResult Failed(string error) => new(false, null, error, false);

    public static UserPasswordResult InactiveAccount(UserUser user, string error) => new(false, user, error, true);

    public static UserPasswordResult DirectSignIn(UserUser user) => new(true, user, null, false);
}
