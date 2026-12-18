using Blogopedia.Observability;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityServer.Host.Areas.Admin.Pages.Identity.ApiResources;

[Authorize(Policy = AdminAuthorizationPolicies.IdentityConfigRead)]
[SecurityHeaders]
public sealed class IndexModel(IdentityConsoleContext console) : IdentityConsolePageModel(console)
{
    public IReadOnlyList<ApiResourceSummary> Resources { get; private set; } = [];

    public IReadOnlyList<string> ApiScopes { get; private set; } = [];

    [BindProperty]
    public ApiResourceInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            await LoadListsAsync(cancellationToken);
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
            await LoadListsAsync(cancellationToken);
            if (!ModelState.IsValid || !RequireUnlocked())
            {
                return this.Complete(Page());
            }

            var result = await Config.CreateApiResourceAsync(Input, Actor, cancellationToken);
            if (!result.Succeeded)
            {
                AddResultErrors(
                    result,
                    nameof(Input),
                    nameof(ApiResourceInput.Name),
                    nameof(ApiResourceInput.Scopes),
                    nameof(ApiResourceInput.UserClaims));
                return this.Complete(Page());
            }

            return Saved($"API resource {Input.Name.Trim()} created.", $"/admin/identity/api-resources/{result.EntityId}");
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    private async Task LoadListsAsync(CancellationToken cancellationToken)
    {
        Resources = await Config.ListApiResourcesAsync(cancellationToken);
        ApiScopes = (await Config.GetScopeChoicesAsync(cancellationToken)).ApiScopes;
    }
}
