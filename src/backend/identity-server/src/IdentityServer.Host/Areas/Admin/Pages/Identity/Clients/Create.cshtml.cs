using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using Duende.IdentityServer;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityServer.Host.Areas.Admin.Pages.Identity.Clients;

[Authorize(Policy = AdminAuthorizationPolicies.IdentityClientManage)]
[SecurityHeaders]
public sealed class CreateModel(IdentityConsoleContext console) : IdentityConsolePageModel(console)
{
    public IReadOnlyList<string> IdentityScopes { get; private set; } = [];

    public IReadOnlyList<string> ApiScopes { get; private set; } = [];

    [BindProperty]
    public ClientCreateInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            Input.Tenant = Tenants.User;
            Input.AllowedScopes = [IdentityServerConstants.StandardScopes.OpenId, IdentityServerConstants.StandardScopes.Profile];
            await LoadChoicesAsync(cancellationToken);
            return Page();
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            KeepOnlyPrefix(nameof(Input));
            await LoadChoicesAsync(cancellationToken);
            if (!ModelState.IsValid || !RequireUnlocked())
            {
                return this.Complete(Page());
            }

            var result = await Config.CreateClientAsync(Input, CanManageSecrets, Actor, cancellationToken);
            if (!result.Succeeded)
            {
                AddResultErrors(
                    result,
                    nameof(Input),
                    nameof(ClientCreateInput.Template),
                    nameof(ClientCreateInput.ClientId),
                    nameof(ClientCreateInput.Tenant),
                    nameof(ClientCreateInput.RedirectUris),
                    nameof(ClientCreateInput.PostLogoutRedirectUris),
                    nameof(ClientCreateInput.AllowedScopes),
                    nameof(ClientCreateInput.AllowOfflineAccess));
                return this.Complete(Page());
            }

            var clientId = Input.ClientId.Trim();
            return Saved(
                $"Client {clientId} registered.",
                $"/admin/identity/clients/{result.EntityId}",
                result.GeneratedSecret,
                result.GeneratedSecret is null ? null : clientId);
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    private async Task LoadChoicesAsync(CancellationToken cancellationToken)
    {
        var choices = await Config.GetScopeChoicesAsync(cancellationToken);
        IdentityScopes = choices.IdentityScopes
            .Where(scope => scope != IdentityServerConstants.StandardScopes.OfflineAccess)
            .ToArray();
        ApiScopes = choices.ApiScopes
            .Where(scope => scope != IdentityServerConstants.StandardScopes.OfflineAccess)
            .ToArray();
    }
}
