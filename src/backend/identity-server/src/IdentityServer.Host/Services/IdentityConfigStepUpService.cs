using System.Globalization;
using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace IdentityServer.Host.Services;

public sealed class IdentityConfigStepUpService(
    UserManager<AdminUser> userManager,
    AdminSecurityCodeService securityCodes,
    IOptions<IdentityAdminOptions> options,
    Serilog.ILogger logger)
{
    public const string VerifiedAtTokenName = AdminSecurityPurposes.IdentityConfigChange + ":VerifiedAt";

    public TimeSpan Window => TimeSpan.FromMinutes(Math.Clamp(options.Value.StepUpMinutes, 1, 60));

    public static string ResolveChannel(AdminUser user) =>
        user.TwoFactorChannel == AdminSecurityChannels.Sms
        && user.PhoneNumberConfirmed
        && !string.IsNullOrWhiteSpace(user.PhoneNumber)
            ? AdminSecurityChannels.Sms
            : AdminSecurityChannels.Email;

    public async Task<AdminCodeIssueResult> SendCodeAsync(
        AdminUser user,
        string sessionId,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var channel = ResolveChannel(user);
            var issue = await securityCodes.IssueAsync(
                user,
                AdminSecurityPurposes.IdentityConfigChange,
                channel,
                contextData: UnlockContext(sessionId),
                cancellationToken: cancellationToken);
            logger.Here().Information(
                "Identity console step-up code requested for {AccountId} on {Channel}. Issued={Issued}",
                user.Id,
                channel,
                issue.Succeeded);
            return issue;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<AdminCodeVerifyResult> UnlockAsync(
        AdminUser user,
        string sessionId,
        string code,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var verify = await securityCodes.VerifyAsync(
                user,
                AdminSecurityPurposes.IdentityConfigChange,
                code,
                expectedContext: UnlockContext(sessionId),
                cancellationToken: cancellationToken);
            if (!verify.IsValid)
            {
                logger.Here().Information("Identity console step-up rejected for {AccountId}", user.Id);
                return verify;
            }

            var payload = string.Create(
                CultureInfo.InvariantCulture,
                $"{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}:{sessionId}");
            var stored = await userManager.SetAuthenticationTokenAsync(
                user,
                AdminSecurityCodeService.TokenProvider,
                VerifiedAtTokenName,
                payload);
            if (!stored.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to store identity console step-up for {user.Id}: {string.Join(", ", stored.Errors.Select(error => error.Description))}");
            }

            logger.Here().Information("Identity console editing unlocked for {AccountId}", user.Id);
            return verify;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<DateTimeOffset?> GetUnlockedUntilAsync(AdminUser user, string sessionId)
    {
        logger.Here().MethodEntered();
        try
        {
            var stored = await userManager.GetAuthenticationTokenAsync(
                user,
                AdminSecurityCodeService.TokenProvider,
                VerifiedAtTokenName);
            if (string.IsNullOrWhiteSpace(stored))
            {
                return null;
            }

            var separator = stored.IndexOf(':');
            if (separator <= 0
                || !long.TryParse(stored[..separator], NumberStyles.None, CultureInfo.InvariantCulture, out var verifiedUnix)
                || !string.Equals(stored[(separator + 1)..], sessionId, StringComparison.Ordinal))
            {
                return null;
            }

            var until = DateTimeOffset.FromUnixTimeSeconds(verifiedUnix).Add(Window);
            return until > DateTimeOffset.UtcNow ? until : null;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task LockAsync(AdminUser user)
    {
        logger.Here().MethodEntered();
        try
        {
            await userManager.RemoveAuthenticationTokenAsync(
                user,
                AdminSecurityCodeService.TokenProvider,
                VerifiedAtTokenName);
            logger.Here().Information("Identity console editing locked for {AccountId}", user.Id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private static string UnlockContext(string sessionId) => $"Unlock:{sessionId}";
}
