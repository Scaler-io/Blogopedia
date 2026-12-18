using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using IdentityServer.Host.Identity;

namespace IdentityServer.Host.Services;

public sealed class AdminTwoFactorCodeService(
    AdminSecurityCodeService securityCodes,
    Serilog.ILogger logger)
{
    public const string TokenProvider = "Blogopedia.AdminTwoFactor";
    public const string TokenName = "Code";
    public const string IssuedAtTokenName = "IssuedAt";
    public static readonly TimeSpan Lifetime = AdminSecurityCodeService.Lifetime;
    public static readonly TimeSpan ResendCooldown = AdminSecurityCodeService.ResendCooldown;

    public async Task<AdminCodeIssueResult> IssueAndShareAsync(AdminUser user, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var channel = user.TwoFactorChannel == AdminSecurityChannels.Sms
                && user.PhoneNumberConfirmed
                && !string.IsNullOrWhiteSpace(user.PhoneNumber)
                    ? AdminSecurityChannels.Sms
                    : AdminSecurityChannels.Email;

            return await securityCodes.IssueAsync(
                user,
                AdminSecurityPurposes.Login,
                channel,
                cancellationToken: cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<bool> VerifyAsync(AdminUser user, string code, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var result = await securityCodes.VerifyAsync(
                user,
                AdminSecurityPurposes.Login,
                code,
                cancellationToken: cancellationToken);
            return result.IsValid;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<int> GetResendWaitSecondsAsync(AdminUser user, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            return await securityCodes.GetResendWaitSecondsAsync(
                user,
                AdminSecurityPurposes.Login,
                cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}

public sealed class AdminTwoFactorCodeInbox
{
    private readonly Dictionary<string, string> _codes = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public void Remember(string accountId, string code) =>
        Remember(accountId, AdminSecurityPurposes.Login, code);

    public void Remember(string accountId, string purpose, string code)
    {
        lock (_gate)
        {
            _codes[Key(accountId, purpose)] = code;
        }
    }

    public bool TryGet(string accountId, out string code) =>
        TryGet(accountId, AdminSecurityPurposes.Login, out code);

    public bool TryGet(string accountId, string purpose, out string code)
    {
        lock (_gate)
        {
            return _codes.TryGetValue(Key(accountId, purpose), out code!);
        }
    }

    public void Forget(string accountId) =>
        Forget(accountId, AdminSecurityPurposes.Login);

    public void Forget(string accountId, string purpose)
    {
        lock (_gate)
        {
            _codes.Remove(Key(accountId, purpose));
        }
    }

    private static string Key(string accountId, string purpose) => $"{accountId}:{purpose}";
}
