using System.Reflection;
using Duende.IdentityServer.Licensing;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Pages.Home;

[AllowAnonymous]
public class Index : PageModel
{
    private readonly UserAuthReturnService _userAuthReturn;

    public Index(UserAuthReturnService userAuthReturn, LicenseInformation? license = null)
    {
        _userAuthReturn = userAuthReturn;
        License = license;
    }

    public string Version
    {
        get => typeof(Duende.IdentityServer.Hosting.IdentityServerMiddleware).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion.Split('+').First()
            ?? "unavailable";
    }
    public LicenseInformation? License { get; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (IdentityStaffAccess.IsUserTenant(User))
        {
            return Redirect(await _userAuthReturn.GetAccountCenterBackUrlAsync(HttpContext, cancellationToken));
        }

        return Page();
    }
}
