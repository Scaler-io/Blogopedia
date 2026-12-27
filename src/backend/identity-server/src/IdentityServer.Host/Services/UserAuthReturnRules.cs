namespace IdentityServer.Host.Services;

/// <summary>Validates user-tenant return tickets without trusting browser-supplied destinations.</summary>
public static class UserAuthReturnRules
{
    public const string TicketQueryName = "rid";
    public const string CookieName = "blogopedia.ids.user-return";
    public const string ProtectorPurpose = "Blogopedia.Identity.UserAuthReturn";
    public const string TicketProtectorPurpose = "Blogopedia.Identity.UserAuthReturnTicket";
    public static readonly TimeSpan TicketLifetime = TimeSpan.FromHours(24);

    public static bool IsUserAccountPath(PathString path) =>
        path.StartsWithSegments("/user/account");

    public static bool IsUserManagePath(PathString path) =>
        path.StartsWithSegments("/user/account/manage");
}
