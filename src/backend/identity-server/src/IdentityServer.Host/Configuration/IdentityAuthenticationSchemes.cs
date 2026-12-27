namespace IdentityServer.Host.Configuration;

public static class IdentityAuthenticationSchemes
{
    public const string Selector = "Blogopedia.Ids";
    public const string User = "Blogopedia.User";
    public const string UserCookieName = "blogopedia.ids.user";
    public const string UserTwoFactor = "Blogopedia.User.TwoFactor";
    public const string UserTwoFactorCookieName = "blogopedia.ids.user.2fa";
}
