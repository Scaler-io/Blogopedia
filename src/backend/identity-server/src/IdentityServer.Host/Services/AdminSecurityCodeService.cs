using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using IdentityServer.Host.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace IdentityServer.Host.Services;

public sealed partial class AdminSecurityCodeService(
    UserManager<AdminUser> userManager,
    IHostEnvironment environment,
    AdminTwoFactorCodeInbox codeInbox,
    IIdentityEmailEventPublisher emailEvents,
    IHttpContextAccessor httpContextAccessor,
    Serilog.ILogger logger)
{
    public const string TokenProvider = AdminTwoFactorCodeService.TokenProvider;
    public const string PendingPhoneTokenName = "PhoneVerify:PendingPhone";
    public const string PendingTwoFactorTokenName = "TwoFactorToggle:PendingTarget";
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan ResendCooldown = TimeSpan.FromMinutes(1);

    public static bool IsValidE164Phone(string? phoneNumber) =>
        !string.IsNullOrWhiteSpace(phoneNumber) && E164Regex().IsMatch(phoneNumber.Trim());

    public static string NormalizePhone(string phoneNumber) =>
        Regex.Replace(phoneNumber.Trim(), @"[\s\-\(\)]", string.Empty);

    public static string MaskEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return "your email";
        }

        var atIndex = email.IndexOf('@');
        if (atIndex <= 0 || atIndex == email.Length - 1)
        {
            return "***";
        }

        return $"{email[0]}***{email[atIndex..]}";
    }

    public static string MaskPhone(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return "your phone";
        }

        var normalized = NormalizePhone(phoneNumber);
        if (normalized.Length <= 5)
        {
            return "***";
        }

        var prefixLength = normalized.StartsWith('+') ? Math.Min(3, normalized.Length - 3) : Math.Min(2, normalized.Length - 3);
        var prefix = normalized[..prefixLength];
        var suffix = normalized[^3..];
        return $"{prefix} *** *** {suffix}";
    }

    public static string MaskDestination(AdminUser user, string channel, string? overridePhone = null)
    {
        return string.Equals(channel, AdminSecurityChannels.Sms, StringComparison.OrdinalIgnoreCase)
            ? MaskPhone(overridePhone ?? user.PhoneNumber)
            : MaskEmail(user.Email);
    }

    public async Task<AdminCodeIssueResult> IssueAsync(
        AdminUser user,
        string purpose,
        string channel,
        string? targetOverride = null,
        string? contextData = null,
        CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var waitSeconds = await GetResendWaitSecondsAsync(user, purpose, cancellationToken);
            if (waitSeconds > 0)
            {
                logger.Here().Information(
                    "Admin security code issue blocked by cooldown for {AccountId} purpose {Purpose} wait {WaitSeconds}s",
                    user.Id,
                    purpose,
                    waitSeconds);
                return AdminCodeIssueResult.Cooldown(waitSeconds);
            }

            var resolvedChannel = NormalizeChannel(channel);
            string destination;
            if (resolvedChannel == AdminSecurityChannels.Sms)
            {
                destination = targetOverride ?? (user.PhoneNumberConfirmed ? user.PhoneNumber ?? string.Empty : string.Empty);
                if (string.IsNullOrWhiteSpace(destination))
                {
                    return AdminCodeIssueResult.Invalid("Verify a mobile phone number before using SMS verification.");
                }
            }
            else
            {
                destination = targetOverride ?? user.Email ?? string.Empty;
                if (string.IsNullOrWhiteSpace(destination))
                {
                    return AdminCodeIssueResult.Invalid("No email address is configured on this account.");
                }
            }

            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
            var now = DateTimeOffset.UtcNow;
            var expiresAt = now.Add(Lifetime);
            var hash = Hash(user, purpose, resolvedChannel, destination, contextData, code);
            var storedPayload = $"{expiresAt.ToUnixTimeSeconds()}:{resolvedChannel}:{Convert.ToBase64String(Encoding.UTF8.GetBytes(destination))}:{Convert.ToBase64String(Encoding.UTF8.GetBytes(contextData ?? string.Empty))}:{hash}";

            await SetTokenOrThrowAsync(user, CodeTokenName(purpose), storedPayload);
            await SetTokenOrThrowAsync(
                user,
                IssuedAtTokenName(purpose),
                now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
            await userManager.RemoveAuthenticationTokenAsync(user, TokenProvider, AttemptsTokenName(purpose));

            logger.Here().Information(
                "Admin security code issued for {AccountId} purpose {Purpose} channel {Channel}",
                user.Id,
                purpose,
                resolvedChannel);

            var displayName = string.IsNullOrWhiteSpace(user.DisplayName)
                ? user.UserName ?? user.Email ?? user.Id
                : user.DisplayName;
            var correlationId = httpContextAccessor.HttpContext?.TraceIdentifier ?? string.Empty;

            if (purpose == AdminSecurityPurposes.Login && resolvedChannel == AdminSecurityChannels.Email)
            {
                await emailEvents.PublishAsync(
                    new AdminTwoFactorCodeIssued
                    {
                        EventId = Guid.NewGuid(),
                        OccurredAt = now,
                        CorrelationId = correlationId,
                        AccountId = user.Id,
                        Tenant = Tenants.Admin,
                        Email = destination,
                        DisplayName = displayName,
                        Code = code,
                        ExpiresAt = expiresAt
                    },
                    cancellationToken);
            }
            else
            {
                await emailEvents.PublishAsync(
                    new AdminSecurityCodeIssued
                    {
                        EventId = Guid.NewGuid(),
                        OccurredAt = now,
                        CorrelationId = correlationId,
                        AccountId = user.Id,
                        Tenant = Tenants.Admin,
                        Purpose = purpose,
                        Channel = resolvedChannel,
                        Email = resolvedChannel == AdminSecurityChannels.Email ? destination : user.Email,
                        PhoneNumber = resolvedChannel == AdminSecurityChannels.Sms ? destination : null,
                        DisplayName = displayName,
                        Code = code,
                        ExpiresAt = expiresAt
                    },
                    cancellationToken);
            }

            if (environment.IsDevelopment())
            {
                logger.Here().Information(
                    "Development admin security code for {AccountId} purpose {Purpose} channel {Channel}: {TwoFactorCode}",
                    user.Id,
                    purpose,
                    resolvedChannel,
                    code);
                codeInbox.Remember(user.Id, purpose, code);
            }

            return AdminCodeIssueResult.Issued(
                (int)ResendCooldown.TotalSeconds,
                resolvedChannel == AdminSecurityChannels.Sms ? MaskPhone(destination) : MaskEmail(destination));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<AdminCodeVerifyResult> VerifyAsync(
        AdminUser user,
        string purpose,
        string code,
        string? expectedContext = null,
        CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var cleanCode = (code ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal).Trim();
            if (string.IsNullOrWhiteSpace(cleanCode))
            {
                return AdminCodeVerifyResult.Failed("Invalid or expired verification code.");
            }

            var stored = await userManager.GetAuthenticationTokenAsync(user, TokenProvider, CodeTokenName(purpose));
            if (string.IsNullOrWhiteSpace(stored))
            {
                return AdminCodeVerifyResult.Failed("Invalid or expired verification code.");
            }

            if (!TryParseStoredPayload(user, purpose, stored, out var parsed))
            {
                await ClearCodeTokensAsync(user, purpose, removeIssuedAt: false);
                return AdminCodeVerifyResult.Failed("Invalid or expired verification code.");
            }

            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > parsed.ExpiresUnix)
            {
                await ClearCodeTokensAsync(user, purpose, removeIssuedAt: false);
                return AdminCodeVerifyResult.Failed("Verification code has expired. Request a new code.");
            }

            if (expectedContext is not null && !string.Equals(parsed.ContextData, expectedContext, StringComparison.Ordinal))
            {
                return AdminCodeVerifyResult.Failed("Verification code does not match the requested change. Request a new code.");
            }

            var actualHash = parsed.IsLegacyFormat
                ? LegacyHash(user, cleanCode)
                : Hash(user, purpose, parsed.Channel, parsed.Destination, parsed.ContextData, cleanCode);

            var matched = parsed.ExpectedHash.Length == actualHash.Length
                && CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(parsed.ExpectedHash),
                    Encoding.UTF8.GetBytes(actualHash));

            if (!matched)
            {
                var attempts = await IncrementFailedAttemptsAsync(user, purpose);
                if (attempts >= MaxFailedAttempts)
                {
                    await ClearCodeTokensAsync(user, purpose, removeIssuedAt: false);
                    codeInbox.Forget(user.Id, purpose);
                    logger.Here().Warning(
                        "Admin security code invalidated after {AttemptCount} failed attempts for {AccountId} purpose {Purpose}",
                        attempts,
                        user.Id,
                        purpose);
                    return AdminCodeVerifyResult.Failed("Too many incorrect attempts. Request a new verification code.");
                }

                return AdminCodeVerifyResult.Failed(purpose == AdminSecurityPurposes.Login
                    ? "Invalid verification code"
                    : "Invalid verification code.");
            }

            await ClearCodeTokensAsync(user, purpose, removeIssuedAt: true);
            codeInbox.Forget(user.Id, purpose);
            return AdminCodeVerifyResult.Succeeded(parsed.Channel, parsed.Destination, parsed.ContextData);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<int> GetResendWaitSecondsAsync(
        AdminUser user,
        string purpose,
        CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var stored = await userManager.GetAuthenticationTokenAsync(user, TokenProvider, IssuedAtTokenName(purpose));
            if (!long.TryParse(stored, NumberStyles.None, CultureInfo.InvariantCulture, out var issuedUnix))
            {
                return 0;
            }

            var elapsed = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - issuedUnix;
            var remaining = (int)ResendCooldown.TotalSeconds - (int)elapsed;
            return remaining > 0 ? remaining : 0;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task SetPendingPhoneAsync(AdminUser user, string normalizedPhone)
    {
        logger.Here().MethodEntered();
        try
        {
            await SetTokenOrThrowAsync(user, PendingPhoneTokenName, normalizedPhone);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<string?> GetPendingPhoneAsync(AdminUser user)
    {
        logger.Here().MethodEntered();
        try
        {
            return await userManager.GetAuthenticationTokenAsync(user, TokenProvider, PendingPhoneTokenName);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task ClearPendingPhoneAsync(AdminUser user)
    {
        logger.Here().MethodEntered();
        try
        {
            await userManager.RemoveAuthenticationTokenAsync(user, TokenProvider, PendingPhoneTokenName);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public static string CodeTokenName(string purpose) =>
        purpose == AdminSecurityPurposes.Login
            ? AdminTwoFactorCodeService.TokenName
            : $"{purpose}:Code";

    public static string IssuedAtTokenName(string purpose) =>
        purpose == AdminSecurityPurposes.Login
            ? AdminTwoFactorCodeService.IssuedAtTokenName
            : $"{purpose}:IssuedAt";

    public static string AttemptsTokenName(string purpose) => $"{purpose}:Attempts";

    private static string NormalizeChannel(string? channel) =>
        string.Equals(channel, AdminSecurityChannels.Sms, StringComparison.OrdinalIgnoreCase)
            ? AdminSecurityChannels.Sms
            : AdminSecurityChannels.Email;

    private async Task<int> IncrementFailedAttemptsAsync(AdminUser user, string purpose)
    {
        var tokenName = AttemptsTokenName(purpose);
        var raw = await userManager.GetAuthenticationTokenAsync(user, TokenProvider, tokenName);
        var current = int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
        var next = current + 1;
        await SetTokenOrThrowAsync(user, tokenName, next.ToString(CultureInfo.InvariantCulture));
        return next;
    }

    private async Task ClearCodeTokensAsync(AdminUser user, string purpose, bool removeIssuedAt)
    {
        await userManager.RemoveAuthenticationTokenAsync(user, TokenProvider, CodeTokenName(purpose));
        await userManager.RemoveAuthenticationTokenAsync(user, TokenProvider, AttemptsTokenName(purpose));
        if (removeIssuedAt)
        {
            await userManager.RemoveAuthenticationTokenAsync(user, TokenProvider, IssuedAtTokenName(purpose));
        }
    }

    private async Task SetTokenOrThrowAsync(AdminUser user, string tokenName, string value)
    {
        var result = await userManager.SetAuthenticationTokenAsync(user, TokenProvider, tokenName, value);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to store admin security token {tokenName} for {user.Id}: {string.Join(", ", result.Errors.Select(error => error.Description))}");
        }
    }

    private static bool TryParseStoredPayload(
        AdminUser user,
        string purpose,
        string stored,
        out ParsedPayload payload)
    {
        payload = default;
        var parts = stored.Split(':');
        if (parts.Length == 5
            && long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var expiresUnix))
        {
            try
            {
                var destination = Encoding.UTF8.GetString(Convert.FromBase64String(parts[2]));
                var contextData = Encoding.UTF8.GetString(Convert.FromBase64String(parts[3]));
                payload = new ParsedPayload(expiresUnix, parts[1], destination, contextData, parts[4], IsLegacyFormat: false);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        if (purpose == AdminSecurityPurposes.Login
            && parts.Length == 2
            && long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var legacyExpires))
        {
            payload = new ParsedPayload(
                legacyExpires,
                AdminSecurityChannels.Email,
                user.Email ?? string.Empty,
                string.Empty,
                parts[1],
                IsLegacyFormat: true);
            return true;
        }

        return false;
    }

    private static string Hash(
        AdminUser user,
        string purpose,
        string channel,
        string destination,
        string? contextData,
        string code)
    {
        var material = $"{user.Id}:{user.SecurityStamp}:{purpose}:{channel}:{destination}:{contextData ?? string.Empty}:{code}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(material)));
    }

    private static string LegacyHash(AdminUser user, string code)
    {
        var material = $"{user.Id}:{user.SecurityStamp}:{code}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(material)));
    }

    [GeneratedRegex(@"^\+[1-9][0-9]{7,14}$")]
    private static partial Regex E164Regex();

    private readonly record struct ParsedPayload(
        long ExpiresUnix,
        string Channel,
        string Destination,
        string ContextData,
        string ExpectedHash,
        bool IsLegacyFormat);
}

public sealed record AdminCodeIssueResult(
    bool Succeeded,
    int ResendWaitSeconds,
    string? MaskedDestination,
    string? Error)
{
    public static AdminCodeIssueResult Issued(int resendWaitSeconds, string maskedDestination) =>
        new(true, resendWaitSeconds, maskedDestination, null);

    public static AdminCodeIssueResult Cooldown(int resendWaitSeconds) =>
        new(false, resendWaitSeconds, null, $"You can resend the code in {resendWaitSeconds} seconds.");

    public static AdminCodeIssueResult Invalid(string error) =>
        new(false, 0, null, error);
}

public sealed record AdminCodeVerifyResult(
    bool IsValid,
    string Channel,
    string Destination,
    string ContextData,
    string? Error)
{
    public static AdminCodeVerifyResult Succeeded(string channel, string destination, string contextData) =>
        new(true, channel, destination, contextData, null);

    public static AdminCodeVerifyResult Failed(string error) =>
        new(false, string.Empty, string.Empty, string.Empty, error);
}
