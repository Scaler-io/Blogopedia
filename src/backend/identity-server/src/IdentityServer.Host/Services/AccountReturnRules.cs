namespace IdentityServer.Host.Services;

/// <summary>Validates Account Center return targets without trusting the browser history stack.</summary>
public static class AccountReturnRules
{
    public const string QueryName = "returnUrl";
    public const string CookieName = "blogopedia.ids.account-return";
    public const string FallbackUrl = "/";
    public const int MaxLength = 2048;
    public const string ProtectorPurpose = "Blogopedia.Identity.AccountReturn";

    public static bool IsManagePath(PathString path) =>
        path.StartsWithSegments("/admin/account/manage")
        || path.StartsWithSegments("/user/account/manage");

    public static bool IsSafeLocalReturnUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaxLength)
        {
            return false;
        }

        if (value[0] != '/' || value.StartsWith("//", StringComparison.Ordinal) || value.Contains('\\'))
        {
            return false;
        }

        if (!Uri.TryCreate(value, UriKind.Relative, out _))
        {
            return false;
        }

        var path = value.Split('?', 2)[0];
        return !IsManagePath(path);
    }

    public static bool TryGetHttpOrigin(string? value, out string origin)
    {
        origin = string.Empty;
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaxLength)
        {
            return false;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            return false;
        }

        origin = uri.GetLeftPart(UriPartial.Authority);
        return true;
    }
}
