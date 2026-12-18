using Blogopedia.Observability;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityServer.Host.Areas.Admin.Pages.Identity.IdentityResources;

[Authorize(Policy = AdminAuthorizationPolicies.IdentityConfigRead)]
[SecurityHeaders]
public sealed class EditModel(IdentityConsoleContext console) : IdentityConsolePageModel(console)
{
    public int Id { get; private set; }

    public string ResourceName { get; private set; } = string.Empty;

    public bool IsSystem { get; private set; }

    public IReadOnlyList<string> UsedBy { get; private set; } = [];

    [BindProperty]
    public IdentityResourceInput Input { get; set; } = new();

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

            return await LoadAsync(id, replaceInput: true, cancellationToken) ? Page() : NotFound();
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

            if (!CanManageResources)
            {
                return Forbid();
            }

            KeepOnlyPrefix(nameof(Input));
            ModelState.Remove("Input.Name");
            if (!await LoadAsync(id, replaceInput: false, cancellationToken))
            {
                return NotFound();
            }

            if (!ModelState.IsValid || !RequireUnlocked())
            {
                return this.Complete(Page());
            }

            var result = await Config.UpdateIdentityResourceAsync(id, Input, Actor, cancellationToken);
            if (!result.Succeeded)
            {
                AddResultErrors(result, nameof(Input), nameof(IdentityResourceInput.UserClaims), nameof(IdentityResourceInput.Enabled));
                return this.Complete(Page());
            }

            return Saved($"Identity resource {ResourceName} saved.", $"/admin/identity/identity-resources/{id}");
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

            if (!CanManageResources)
            {
                return Forbid();
            }

            KeepOnlyPrefix(nameof(DeleteInput));
            if (!await LoadAsync(id, replaceInput: true, cancellationToken))
            {
                return NotFound();
            }

            if (!RequireUnlocked())
            {
                return this.Complete(Page());
            }

            if (!ConfirmMatches(DeleteInput.ConfirmName, ResourceName))
            {
                ModelState.AddModelError("DeleteInput.ConfirmName", $"Type {ResourceName} to confirm.");
                return this.Complete(Page());
            }

            var result = await Config.DeleteIdentityResourceAsync(id, Actor, cancellationToken);
            if (!result.Succeeded)
            {
                AddResultErrors(result, nameof(DeleteInput));
                return this.Complete(Page());
            }

            return Saved($"Identity resource {ResourceName} deleted.", "/admin/identity/identity-resources");
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    private async Task<bool> LoadAsync(int id, bool replaceInput, CancellationToken cancellationToken)
    {
        var detail = await Config.GetIdentityResourceAsync(id, cancellationToken);
        if (detail is null)
        {
            return false;
        }

        Id = detail.Id;
        ResourceName = detail.Input.Name;
        IsSystem = detail.IsSystem;
        UsedBy = detail.UsedBy;
        if (replaceInput)
        {
            Input = detail.Input;
        }

        Input.Name = detail.Input.Name;
        return true;
    }

    public sealed class DeleteInputModel
    {
        public string? ConfirmName { get; set; }
    }
}
