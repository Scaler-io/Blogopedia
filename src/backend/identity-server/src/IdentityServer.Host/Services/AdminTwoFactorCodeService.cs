using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using IdentityServer.Host.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace IdentityServer.Host.Services;

public sealed class AdminTwoFactorCodeService(
    UserManager<AdminUser> userManager,
    IHostEnvironment environment,
    AdminTwoFactorCodeInbox codeInbox,
    IIdentityEmailEventPublisher emailEvents,
    IHttpContextAccessor httpContextAccessor,
    Serilog.ILogger logger)
{
    public const string TokenProvider = "Blogopedia.AdminTwoFactor";
    public const string TokenName = "Code";
    public const string IssuedAtTokenName = "IssuedAt";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan ResendCooldown = TimeSpan.FromMinutes(1);

    public async Task IssueAndShareAsync(AdminUser user, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
            var expiresAt = DateTimeOffset.UtcNow.Add(Lifetime);
            var stored = $"{expiresAt.ToUnixTimeSeconds()}:{Hash(user, code)}";
            var result = await userManager.SetAuthenticationTokenAsync(user, TokenProvider, TokenName, stored);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Failed to store admin 2FA code for {user.Id}: {string.Join(", ", result.Errors.Select(error => error.Description))}");
            }

            var issuedAt = await userManager.SetAuthenticationTokenAsync(
                user,
                TokenProvider,
                IssuedAtTokenName,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
            if (!issuedAt.Succeeded)
            {
                throw new InvalidOperationException($"Failed to store admin 2FA issue time for {user.Id}: {string.Join(", ", issuedAt.Errors.Select(error => error.Description))}");
            }

            logger.Here().Information("Admin 2FA code issued for {AccountId}", user.Id);
            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                await emailEvents.PublishAsync(
                    new AdminTwoFactorCodeIssued
                    {
                        EventId = Guid.NewGuid(),
                        OccurredAt = DateTimeOffset.UtcNow,
                        CorrelationId = httpContextAccessor.HttpContext?.TraceIdentifier ?? string.Empty,
                        AccountId = user.Id,
                        Tenant = Tenants.Admin,
                        Email = user.Email,
                        DisplayName = string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName ?? user.Email : user.DisplayName,
                        Code = code,
                        ExpiresAt = expiresAt
                    },
                    cancellationToken);
            }

            if (environment.IsDevelopment())
            {
                logger.Here().Information(
                    "Development admin 2FA code for {AccountId}: {TwoFactorCode}",
                    user.Id,
                    code);
                codeInbox.Remember(user.Id, code);
            }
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
            cancellationToken.ThrowIfCancellationRequested();
            var stored = await userManager.GetAuthenticationTokenAsync(user, TokenProvider, TokenName);
            if (string.IsNullOrWhiteSpace(stored))
            {
                return false;
            }

            var separator = stored.IndexOf(':');
            if (separator <= 0 || separator == stored.Length - 1)
            {
                return false;
            }

            if (!long.TryParse(stored[..separator], NumberStyles.None, CultureInfo.InvariantCulture, out var expiresUnix)
                || DateTimeOffset.UtcNow.ToUnixTimeSeconds() > expiresUnix)
            {
                await userManager.RemoveAuthenticationTokenAsync(user, TokenProvider, TokenName);
                return false;
            }

            var expected = stored[(separator + 1)..];
            var actual = Hash(user, code);
            if (expected.Length != actual.Length)
            {
                return false;
            }

            var matched = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(actual));
            if (!matched)
            {
                return false;
            }

            await userManager.RemoveAuthenticationTokenAsync(user, TokenProvider, TokenName);
            await userManager.RemoveAuthenticationTokenAsync(user, TokenProvider, IssuedAtTokenName);
            codeInbox.Forget(user.Id);
            return true;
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
            cancellationToken.ThrowIfCancellationRequested();
            var stored = await userManager.GetAuthenticationTokenAsync(user, TokenProvider, IssuedAtTokenName);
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

    private static string Hash(AdminUser user, string code)
    {
        var material = $"{user.Id}:{user.SecurityStamp}:{code}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(material)));
    }
}

public sealed class AdminTwoFactorCodeInbox
{
    private readonly Dictionary<string, string> _codes = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public void Remember(string accountId, string code)
    {
        lock (_gate)
        {
            _codes[accountId] = code;
        }
    }

    public bool TryGet(string accountId, out string code)
    {
        lock (_gate)
        {
            return _codes.TryGetValue(accountId, out code!);
        }
    }

    public void Forget(string accountId)
    {
        lock (_gate)
        {
            _codes.Remove(accountId);
        }
    }
}
