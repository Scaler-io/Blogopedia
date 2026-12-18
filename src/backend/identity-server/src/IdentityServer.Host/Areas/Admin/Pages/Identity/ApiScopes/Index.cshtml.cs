using Blogopedia.Observability;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityServer.Host.Areas.Admin.Pages.Identity.ApiScopes;

[Authorize(Policy = AdminAuthorizationPolicies.IdentityConfigRead)]
[SecurityHeaders]
public sealed class IndexModel(IdentityConsoleContext console) : IdentityConsolePageModel(console)
{
    public IReadOnlyList<ApiScopeSummary> Scopes { get; private set; } = [];

    [BindProperty]
    public ApiScopeInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            Scopes = await Config.ListApiScopesAsync(cancellationToken);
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
            Scopes = await Config.ListApiScopesAsync(cancellationToken);
            if (!ModelState.IsValid || !RequireUnlocked())
            {
                return this.Complete(Page());
            }

            var result = await Config.CreateApiScopeAsync(Input, Actor, cancellationToken);
            if (!result.Succeeded)
            {
                AddResultErrors(result, nameof(Input), nameof(ApiScopeInput.Name), nameof(ApiScopeInput.UserClaims));
                return this.Complete(Page());
            }

            return Saved($"API scope {Input.Name.Trim()} created.", $"/admin/identity/api-scopes/{result.EntityId}");
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }
}
