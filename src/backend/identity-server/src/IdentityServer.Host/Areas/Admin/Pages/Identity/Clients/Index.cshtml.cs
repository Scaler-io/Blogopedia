using Blogopedia.Observability;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityServer.Host.Areas.Admin.Pages.Identity.Clients;

[Authorize(Policy = AdminAuthorizationPolicies.IdentityConfigRead)]
[SecurityHeaders]
public sealed class IndexModel(IdentityConsoleContext console) : IdentityConsolePageModel(console)
{
    public IReadOnlyList<ClientSummary> Clients { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            Clients = await Config.ListClientsAsync(cancellationToken);
            return Page();
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }
}
