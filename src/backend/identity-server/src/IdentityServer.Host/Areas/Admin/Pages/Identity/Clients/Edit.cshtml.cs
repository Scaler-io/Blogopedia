using Blogopedia.Observability;
using Duende.IdentityServer;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityServer.Host.Areas.Admin.Pages.Identity.Clients;

[Authorize(Policy = AdminAuthorizationPolicies.IdentityConfigRead)]
[SecurityHeaders]
public sealed class EditModel(IdentityConsoleContext console) : IdentityConsolePageModel(console)
{
    private static readonly string[] SettingsFields =
    [
        nameof(ClientSettingsInput.ClientName),
        nameof(ClientSettingsInput.Description),
        nameof(ClientSettingsInput.Enabled),
        nameof(ClientSettingsInput.Tenant),
        nameof(ClientSettingsInput.RequireClientSecret),
        nameof(ClientSettingsInput.GrantTypes),
        nameof(ClientSettingsInput.AllowedScopes),
        nameof(ClientSettingsInput.RedirectUris),
        nameof(ClientSettingsInput.PostLogoutRedirectUris),
        nameof(ClientSettingsInput.AllowedCorsOrigins),
        nameof(ClientSettingsInput.AllowOfflineAccess),
        nameof(ClientSettingsInput.AccessTokenLifetime),
        nameof(ClientSettingsInput.IdentityTokenLifetime),
        nameof(ClientSettingsInput.AuthorizationCodeLifetime),
        nameof(ClientSettingsInput.AbsoluteRefreshTokenLifetime),
        nameof(ClientSettingsInput.SlidingRefreshTokenLifetime),
        nameof(ClientSettingsInput.RefreshTokenUsage),
        nameof(ClientSettingsInput.RefreshTokenExpiration),
        nameof(ClientSettingsInput.AccessTokenType)
    ];

    public int Id { get; private set; }

    public string ClientId { get; private set; } = string.Empty;

    public bool IsSystem { get; private set; }

    public DateTime Created { get; private set; }

    public DateTime? Updated { get; private set; }

    public IReadOnlyList<ClientSecretSummary> Secrets { get; private set; } = [];

    public IReadOnlyList<string> IdentityScopes { get; private set; } = [];

    public IReadOnlyList<string> ApiScopes { get; private set; } = [];

    [BindProperty]
    public ClientSettingsInput Settings { get; set; } = new();

    [BindProperty]
    public ClientSecretInput SecretInput { get; set; } = new();

    [BindProperty]
    public DeleteInputModel DeleteInput { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            return await LoadAsync(id, replaceSettings: true, cancellationToken) ? Page() : NotFound();
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(int id, CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            if (!CanManageClients)
            {
                return Forbid();
            }

            KeepOnlyPrefix(nameof(Settings));
            if (!await LoadAsync(id, replaceSettings: false, cancellationToken))
            {
                return NotFound();
            }

            if (!ModelState.IsValid || !RequireUnlocked())
            {
                return this.Complete(Page());
            }

            var result = await Config.UpdateClientAsync(id, Settings, Actor, cancellationToken);
            if (!result.Succeeded)
            {
                AddResultErrors(result, nameof(Settings), SettingsFields);
                return this.Complete(Page());
            }

            return Saved($"Client {ClientId} saved.", $"/admin/identity/clients/{id}");
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostCreateSecretAsync(int id, CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            if (!CanManageSecrets)
            {
                return Forbid();
            }

            KeepOnlyPrefix(nameof(SecretInput));
            if (!await LoadAsync(id, replaceSettings: true, cancellationToken))
            {
                return NotFound();
            }

            if (!ModelState.IsValid || !RequireUnlocked())
            {
                return this.Complete(Page());
            }

            var result = await Config.CreateClientSecretAsync(id, SecretInput, Actor, cancellationToken);
            if (!result.Succeeded)
            {
                AddResultErrors(
                    result,
                    nameof(SecretInput),
                    nameof(ClientSecretInput.Description),
                    nameof(ClientSecretInput.ExpiresInDays));
                return this.Complete(Page());
            }

            return Saved(
                $"New secret generated for {ClientId}.",
                $"/admin/identity/clients/{id}",
                result.GeneratedSecret,
                ClientId);
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostRevokeSecretAsync(int id, int secretId, CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            if (!CanManageSecrets)
            {
                return Forbid();
            }

            ModelState.Clear();
            if (!await LoadAsync(id, replaceSettings: true, cancellationToken))
            {
                return NotFound();
            }

            if (!RequireUnlocked())
            {
                return this.Complete(Page());
            }

            var result = await Config.RevokeClientSecretAsync(id, secretId, Actor, cancellationToken);
            if (!result.Succeeded)
            {
                AddResultErrors(result, nameof(SecretInput));
                return this.Complete(Page());
            }

            return Saved($"Secret revoked for {ClientId}.", $"/admin/identity/clients/{id}");
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            if (!CanManageClients)
            {
                return Forbid();
            }

            KeepOnlyPrefix(nameof(DeleteInput));
            if (!await LoadAsync(id, replaceSettings: true, cancellationToken))
            {
                return NotFound();
            }

            if (!RequireUnlocked())
            {
                return this.Complete(Page());
            }

            if (!ConfirmMatches(DeleteInput.ConfirmName, ClientId))
            {
                ModelState.AddModelError("DeleteInput.ConfirmName", $"Type {ClientId} to confirm.");
                return this.Complete(Page());
            }

            var result = await Config.DeleteClientAsync(id, Actor, cancellationToken);
            if (!result.Succeeded)
            {
                AddResultErrors(result, nameof(DeleteInput));
                return this.Complete(Page());
            }

            return Saved($"Client {ClientId} deleted.", "/admin/identity/clients");
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    private async Task<bool> LoadAsync(int id, bool replaceSettings, CancellationToken cancellationToken)
    {
        var detail = await Config.GetClientAsync(id, cancellationToken);
        if (detail is null)
        {
            return false;
        }

        Id = detail.Id;
        ClientId = detail.ClientId;
        IsSystem = detail.IsSystem;
        Created = detail.Created;
        Updated = detail.Updated;
        Secrets = detail.Secrets;
        var choices = await Config.GetScopeChoicesAsync(cancellationToken);
        IdentityScopes = choices.IdentityScopes
            .Where(scope => scope != IdentityServerConstants.StandardScopes.OfflineAccess)
            .ToArray();
        ApiScopes = choices.ApiScopes
            .Where(scope => scope != IdentityServerConstants.StandardScopes.OfflineAccess)
            .ToArray();
        if (replaceSettings)
        {
            Settings = detail.Settings;
        }

        return true;
    }

    public sealed class DeleteInputModel
    {
        public string? ConfirmName { get; set; }
    }
}
