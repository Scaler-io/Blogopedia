using Blogopedia.Observability;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityServer.Host.Areas.Admin.Pages.Identity.IdentityResources;

[Authorize(Policy = AdminAuthorizationPolicies.IdentityConfigRead)]
[SecurityHeaders]
public sealed class IndexModel(IdentityConsoleContext console) : IdentityConsolePageModel(console)
{
    public IReadOnlyList<IdentityResourceSummary> Resources { get; private set; } = [];

    [BindProperty]
    public IdentityResourceInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            Resources = await Config.ListIdentityResourcesAsync(cancellationToken);
            return Page();
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            if (!CanManageResources)
            {
                return Forbid();
            }

            KeepOnlyPrefix(nameof(Input));
            Resources = await Config.ListIdentityResourcesAsync(cancellationToken);
            if (!ModelState.IsValid || !RequireUnlocked())
            {
                return this.Complete(Page());
            }

            var result = await Config.CreateIdentityResourceAsync(Input, Actor, cancellationToken);
            if (!result.Succeeded)
            {
                AddResultErrors(result, nameof(Input), nameof(IdentityResourceInput.Name), nameof(IdentityResourceInput.UserClaims));
                return this.Complete(Page());
            }

            return Saved($"Identity resource {Input.Name.Trim()} created.", $"/admin/identity/identity-resources/{result.EntityId}");
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }
}
