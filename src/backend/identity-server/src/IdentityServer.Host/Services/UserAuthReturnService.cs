using System.Text.Json;
using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using Duende.IdentityServer.EntityFramework.DbContexts;
using Duende.IdentityServer.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Host.Services;

/// <summary>Keeps User web return destinations across register, confirm, login, and Account Center.</summary>
public sealed class UserAuthReturnService(
    ConfigurationDbContext configurationDb,
    IDataProtectionProvider dataProtection,
    Serilog.ILogger logger)
{
    private const string UrlItemKey = "Blogopedia.UserAuthReturnUrl";
    private const string RidItemKey = "Blogopedia.UserAuthReturnRid";
    private readonly IDataProtector _cookieProtector = dataProtection.CreateProtector(UserAuthReturnRules.ProtectorPurpose);
    private readonly IDataProtector _ticketProtector = dataProtection.CreateProtector(UserAuthReturnRules.TicketProtectorPurpose);

    public async Task CaptureAsync(HttpContext context, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var rid = ReadRid(context);
            if (!string.IsNullOrWhiteSpace(rid))
            {
                if (TryUnprotectTicket(rid, out var ticketUrl)
                    && await IsAllowedUserWebUrlAsync(ticketUrl, cancellationToken))
                {
                    Store(context, ticketUrl);
                    IssueRid(context, ticketUrl);
                    logger.Here().Information("Restored a signed User web return ticket");
                    return;
                }

                logger.Here().Information("Ignored a User web return ticket that was missing, altered, or expired");
            }

            var candidate = context.Request.Query[AccountReturnRules.QueryName].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                if (await IsAllowedUserWebUrlAsync(candidate, cancellationToken))
                {
                    Store(context, candidate);
                    IssueRid(context, candidate);
                    logger.Here().Information("Stored a User web return URL for this browser session");
                    return;
                }

                logger.Here().Information("Ignored a User web return URL that is not an allowed client address");
            }

            if (TryReadStoredReturnUrl(context, out var stored)
                && await IsAllowedUserWebUrlAsync(stored, cancellationToken))
            {
                context.Items[UrlItemKey] = stored;
                IssueRid(context, stored);
                return;
            }

            var fallback = await GetUserWebHomeAsync(cancellationToken);
            Store(context, fallback);
            IssueRid(context, fallback);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<string> GetAccountCenterBackUrlAsync(
        HttpContext context,
        CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            return await ResolveUserWebUrlAsync(context, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<string> GetUserWebHomeAsync(CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var origin = await GetPreferredUserWebOriginAsync(null, cancellationToken);
            return string.IsNullOrWhiteSpace(origin) ? "/" : origin.TrimEnd('/') + "/";
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<string> ResolveLoginRedirectAsync(
        HttpContext context,
        IIdentityServerInteractionService interaction,
        string? returnUrl,
        CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && interaction.IsValidReturnUrl(returnUrl))
            {
                return returnUrl;
            }

            if (!string.IsNullOrWhiteSpace(returnUrl)
                && AccountReturnRules.IsSafeLocalReturnUrl(returnUrl)
                && returnUrl != "/")
            {
                return returnUrl;
            }

            var userWebUrl = await ResolveUserWebUrlAsync(context, cancellationToken);
            return BuildUserWebLoginStart(userWebUrl);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public string Href(HttpContext context, string path)
    {
        var rid = CurrentRid(context);
        if (string.IsNullOrWhiteSpace(rid))
        {
            return path;
        }

        var separator = path.Contains('?', StringComparison.Ordinal) ? "&" : "?";
        return $"{path}{separator}{UserAuthReturnRules.TicketQueryName}={Uri.EscapeDataString(rid)}";
    }

    public string CurrentRid(HttpContext context) =>
        context.Items[RidItemKey] as string ?? string.Empty;

    public void Clear(HttpContext context)
    {
        logger.Here().MethodEntered();
        try
        {
            context.Response.Cookies.Delete(UserAuthReturnRules.CookieName, CookieOptions(context));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task<string> ResolveUserWebUrlAsync(HttpContext context, CancellationToken cancellationToken)
    {
        if (context.Items[UrlItemKey] is string captured
            && await IsAllowedUserWebUrlAsync(captured, cancellationToken))
        {
            return captured;
        }

        if (TryReadStoredReturnUrl(context, out var stored)
            && await IsAllowedUserWebUrlAsync(stored, cancellationToken))
        {
            return stored;
        }

        return await GetUserWebHomeAsync(cancellationToken);
    }

    private void Store(HttpContext context, string returnUrl)
    {
        context.Items[UrlItemKey] = returnUrl;
        context.Response.Cookies.Append(
            UserAuthReturnRules.CookieName,
            _cookieProtector.Protect(returnUrl),
            CookieOptions(context));
    }

    private void IssueRid(HttpContext context, string returnUrl)
    {
        var ticket = new UserAuthReturnTicket
        {
            ReturnUrl = returnUrl,
            ExpiresUnix = DateTimeOffset.UtcNow.Add(UserAuthReturnRules.TicketLifetime).ToUnixTimeSeconds()
        };
        context.Items[RidItemKey] = _ticketProtector.Protect(JsonSerializer.Serialize(ticket));
    }

    private bool TryUnprotectTicket(string rid, out string returnUrl)
    {
        returnUrl = string.Empty;
        try
        {
            var json = _ticketProtector.Unprotect(rid);
            var ticket = JsonSerializer.Deserialize<UserAuthReturnTicket>(json);
            if (ticket is null
                || string.IsNullOrWhiteSpace(ticket.ReturnUrl)
                || ticket.ExpiresUnix < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            {
                return false;
            }

            returnUrl = ticket.ReturnUrl;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private bool TryReadStoredReturnUrl(HttpContext context, out string candidate)
    {
        candidate = string.Empty;
        if (!context.Request.Cookies.TryGetValue(UserAuthReturnRules.CookieName, out var protectedValue)
            || string.IsNullOrWhiteSpace(protectedValue))
        {
            return false;
        }

        try
        {
            candidate = _cookieProtector.Unprotect(protectedValue);
            return !string.IsNullOrWhiteSpace(candidate);
        }
        catch (Exception)
        {
            candidate = string.Empty;
            return false;
        }
    }

    private async Task<bool> IsAllowedUserWebUrlAsync(string candidate, CancellationToken cancellationToken)
    {
        if (!AccountReturnRules.TryGetHttpOrigin(candidate, out var origin))
        {
            return false;
        }

        var allowed = await LoadUserClientOriginsAsync(cancellationToken);
        return allowed.Contains(origin);
    }

    private async Task<string> GetPreferredUserWebOriginAsync(string? preferredOrigin, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(preferredOrigin))
        {
            var allowed = await LoadUserClientOriginsAsync(cancellationToken);
            if (allowed.Contains(preferredOrigin))
            {
                return preferredOrigin;
            }
        }

        var userWeb = await LoadClientOriginsAsync(Clients.UserWeb, cancellationToken);
        if (userWeb.Count > 0)
        {
            return PreferComposeOrigin(userWeb);
        }

        var userSpa = await LoadClientOriginsAsync(Clients.UserSpa, cancellationToken);
        return userSpa.Count > 0 ? PreferComposeOrigin(userSpa) : string.Empty;
    }

    private async Task<HashSet<string>> LoadUserClientOriginsAsync(CancellationToken cancellationToken)
    {
        var origins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var clientId in new[] { Clients.UserWeb, Clients.UserSpa, Clients.Mobile })
        {
            foreach (var origin in await LoadClientOriginsAsync(clientId, cancellationToken))
            {
                origins.Add(origin);
            }
        }

        return origins;
    }

    private async Task<HashSet<string>> LoadClientOriginsAsync(string clientId, CancellationToken cancellationToken)
    {
        var client = await configurationDb.Clients
            .AsNoTracking()
            .Where(row => row.Enabled && row.ClientId == clientId)
            .Include(row => row.RedirectUris)
            .Include(row => row.PostLogoutRedirectUris)
            .Include(row => row.AllowedCorsOrigins)
            .FirstOrDefaultAsync(cancellationToken);

        var origins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (client is null)
        {
            return origins;
        }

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

        return origins;
    }

    private static string PreferComposeOrigin(HashSet<string> origins)
    {
        var compose = origins.FirstOrDefault(origin => origin.Contains(":4301", StringComparison.Ordinal));
        return compose ?? origins.OrderBy(origin => origin, StringComparer.OrdinalIgnoreCase).First();
    }

    private static string BuildUserWebLoginStart(string userWebUrl)
    {
        if (!Uri.TryCreate(userWebUrl, UriKind.Absolute, out var uri))
        {
            return userWebUrl;
        }

        var path = string.IsNullOrEmpty(uri.PathAndQuery) ? "/" : uri.PathAndQuery;
        if (path[0] != '/')
        {
            path = "/" + path;
        }

        return $"{uri.GetLeftPart(UriPartial.Authority)}/auth/login?returnUrl={Uri.EscapeDataString(path)}";
    }

    private static string? ReadRid(HttpContext context)
    {
        var query = context.Request.Query[UserAuthReturnRules.TicketQueryName].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(query))
        {
            return query;
        }

        return null;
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
