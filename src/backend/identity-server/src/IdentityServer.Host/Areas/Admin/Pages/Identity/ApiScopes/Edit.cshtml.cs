using Blogopedia.Observability;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityServer.Host.Areas.Admin.Pages.Identity.ApiScopes;

[Authorize(Policy = AdminAuthorizationPolicies.IdentityConfigRead)]
[SecurityHeaders]
public sealed class EditModel(IdentityConsoleContext console) : IdentityConsolePageModel(console)
{
    public int Id { get; private set; }

    public string ScopeName { get; private set; } = string.Empty;

    public bool IsSystem { get; private set; }

    public IReadOnlyList<string> UsedBy { get; private set; } = [];

    [BindProperty]
    public ApiScopeInput Input { get; set; } = new();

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

            if (!await LoadAsync(id, replaceInput: true, cancellationToken))
            {
                return NotFound();
            }

            return Page();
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

            var result = await Config.UpdateApiScopeAsync(id, Input, Actor, cancellationToken);
            if (!result.Succeeded)
            {
                AddResultErrors(result, nameof(Input), nameof(ApiScopeInput.UserClaims), nameof(ApiScopeInput.Enabled));
                return this.Complete(Page());
            }

            return Saved($"API scope {ScopeName} saved.", $"/admin/identity/api-scopes/{id}");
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

            if (!ConfirmMatches(DeleteInput.ConfirmName, ScopeName))
            {
                ModelState.AddModelError("DeleteInput.ConfirmName", $"Type {ScopeName} to confirm.");
                return this.Complete(Page());
            }

            var result = await Config.DeleteApiScopeAsync(id, Actor, cancellationToken);
            if (!result.Succeeded)
            {
                AddResultErrors(result, nameof(DeleteInput));
                return this.Complete(Page());
            }

            return Saved($"API scope {ScopeName} deleted.", "/admin/identity/api-scopes");
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    private async Task<bool> LoadAsync(int id, bool replaceInput, CancellationToken cancellationToken)
    {
        var detail = await Config.GetApiScopeAsync(id, cancellationToken);
        if (detail is null)
        {
            return false;
        }

        Id = detail.Id;
        ScopeName = detail.Input.Name;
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
