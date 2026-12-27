using Blogopedia.Observability;
using Duende.IdentityServer.EntityFramework.DbContexts;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Host.Services;

/// <summary>Remembers the SPA or Identity page that opened Account Center, across later Identity navigation.</summary>
public sealed class AccountReturnService(
    ConfigurationDbContext configurationDb,
    IDataProtectionProvider dataProtection,
    Serilog.ILogger logger)
{
    private const string ItemKey = "Blogopedia.AccountReturnUrl";
    private readonly IDataProtector _protector = dataProtection.CreateProtector(AccountReturnRules.ProtectorPurpose);

    public async Task CaptureAsync(HttpContext context, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var candidate = context.Request.Query[AccountReturnRules.QueryName].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(candidate))
            {
                return;
            }

            if (!await IsAllowedAsync(candidate, cancellationToken))
            {
                logger.Here().Information("Ignored an Account Center return URL that is not an allowed local or client address");
                return;
            }

            if (AccountReturnRules.IsSafeLocalReturnUrl(candidate)
                && TryReadStoredReturnUrl(context, out var stored)
                && !AccountReturnRules.IsSafeLocalReturnUrl(stored)
                && await IsAllowedAsync(stored, cancellationToken))
            {
                context.Items[ItemKey] = stored;
                logger.Here().Information("Kept the existing Account Center SPA return URL");
                return;
            }

            context.Items[ItemKey] = candidate;
            context.Response.Cookies.Append(
                AccountReturnRules.CookieName,
                _protector.Protect(candidate),
                CookieOptions(context));
            logger.Here().Information("Stored Account Center return URL for this browser session");
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<string> GetReturnUrlAsync(HttpContext context, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            if (context.Items[ItemKey] is string captured
                && await IsAllowedAsync(captured, cancellationToken))
            {
                return captured;
            }

            if (!TryReadStoredReturnUrl(context, out var candidate))
            {
                if (context.Request.Cookies.ContainsKey(AccountReturnRules.CookieName))
                {
                    Clear(context);
                }

                return AccountReturnRules.FallbackUrl;
            }

            return await IsAllowedAsync(candidate, cancellationToken)
                ? candidate
                : AccountReturnRules.FallbackUrl;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public void Clear(HttpContext context)
    {
        logger.Here().MethodEntered();
        try
        {
            context.Response.Cookies.Delete(AccountReturnRules.CookieName, CookieOptions(context));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private bool TryReadStoredReturnUrl(HttpContext context, out string candidate)
    {
        candidate = string.Empty;
        if (!context.Request.Cookies.TryGetValue(AccountReturnRules.CookieName, out var protectedValue)
            || string.IsNullOrWhiteSpace(protectedValue))
        {
            return false;
        }

        try
        {
            candidate = _protector.Unprotect(protectedValue);
            return !string.IsNullOrWhiteSpace(candidate);
        }
        catch (Exception)
        {
            candidate = string.Empty;
            return false;
        }
    }

    private async Task<bool> IsAllowedAsync(string candidate, CancellationToken cancellationToken)
    {
        if (AccountReturnRules.IsSafeLocalReturnUrl(candidate))
        {
            return true;
        }

        if (!AccountReturnRules.TryGetHttpOrigin(candidate, out var origin))
        {
            return false;
        }

        var allowed = await LoadAllowedOriginsAsync(cancellationToken);
        return allowed.Contains(origin);
    }

    private async Task<HashSet<string>> LoadAllowedOriginsAsync(CancellationToken cancellationToken)
    {
        var clients = await configurationDb.Clients
            .AsNoTracking()
            .Where(client => client.Enabled)
            .Include(client => client.AllowedCorsOrigins)
            .Include(client => client.RedirectUris)
            .Include(client => client.PostLogoutRedirectUris)
            .ToListAsync(cancellationToken);

        var origins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var client in clients)
        {
            foreach (var cors in client.AllowedCorsOrigins)
            {
                AddOrigin(origins, cors.Origin);
            }

            foreach (var redirect in client.RedirectUris)
            {
                AddOrigin(origins, redirect.RedirectUri);
            }

            foreach (var redirect in client.PostLogoutRedirectUris)
            {
                AddOrigin(origins, redirect.PostLogoutRedirectUri);
            }
        }

        return origins;
    }

    private static void AddOrigin(HashSet<string> origins, string? value)
    {
        if (AccountReturnRules.TryGetHttpOrigin(value, out var origin))
        {
            origins.Add(origin);
            return;
        }

        if (!string.IsNullOrWhiteSpace(value)
            && Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && string.IsNullOrEmpty(uri.UserInfo))
        {
            origins.Add(uri.GetLeftPart(UriPartial.Authority));
        }
    }

    private static CookieOptions CookieOptions(HttpContext context) => new()
    {
        HttpOnly = true,
        IsEssential = true,
        SameSite = SameSiteMode.Lax,
        Secure = context.Request.IsHttps,
        Path = "/"
    };
}
