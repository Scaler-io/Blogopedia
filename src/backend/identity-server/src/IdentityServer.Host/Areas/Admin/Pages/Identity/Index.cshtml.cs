using Blogopedia.Observability;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityServer.Host.Areas.Admin.Pages.Identity;

[Authorize(Policy = AdminAuthorizationPolicies.IdentityConfigRead)]
[SecurityHeaders]
public sealed class IndexModel(IdentityConsoleContext console) : IdentityConsolePageModel(console)
{
    public IdentityConfigOverview Overview { get; private set; } = new(0, 0, 0, 0, 0);

    [BindProperty]
    public UnlockInputModel UnlockInput { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            Overview = await Config.GetOverviewAsync(cancellationToken);
            return Page();
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostSendUnlockCodeAsync(string? returnUrl, CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            if (!CanWriteAnything)
            {
                return Forbid();
            }

            ModelState.Clear();
            Overview = await Config.GetOverviewAsync(cancellationToken);
            var issue = await Console.StepUp.SendCodeAsync(CurrentUser!, SessionId, cancellationToken);
            if (!issue.Succeeded)
            {
                ModelState.AddModelError("UnlockInput.Code", issue.Error ?? "Could not send a verification code.");
                return this.Complete(Page(), retryAfterSeconds: issue.ResendWaitSeconds > 0 ? issue.ResendWaitSeconds : null);
            }

            var status = $"Verification code sent to {issue.MaskedDestination}.";
            return this.Complete(Page(), statusMessage: status, retryAfterSeconds: issue.ResendWaitSeconds);
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostUnlockAsync(string? returnUrl, CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            if (!CanWriteAnything)
            {
                return Forbid();
            }

            KeepOnlyPrefix(nameof(UnlockInput));
            Overview = await Config.GetOverviewAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(UnlockInput.Code))
            {
                ModelState.AddModelError("UnlockInput.Code", "Enter the verification code.");
                return this.Complete(Page());
            }

            var verify = await Console.StepUp.UnlockAsync(CurrentUser!, SessionId, UnlockInput.Code, cancellationToken);
            if (!verify.IsValid)
            {
                ModelState.AddModelError("UnlockInput.Code", verify.Error ?? "Invalid verification code.");
                return this.Complete(Page());
            }

            var until = DateTimeOffset.UtcNow.Add(Console.StepUp.Window);
            return Saved($"Editing unlocked until {until:HH:mm} UTC.", SafeReturnUrl(returnUrl));
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostLockAsync(string? returnUrl, CancellationToken cancellationToken)
    {
        Logger.Here().MethodEntered();
        try
        {
            if (!await LoadConsoleAsync(cancellationToken))
            {
                return Challenge();
            }

            await Console.StepUp.LockAsync(CurrentUser!);
            return Saved("Editing locked.", SafeReturnUrl(returnUrl));
        }
        finally
        {
            Logger.Here().MethodExited();
        }
    }

    private string SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl)
        && Url.IsLocalUrl(returnUrl)
        && returnUrl.StartsWith("/admin/identity", StringComparison.OrdinalIgnoreCase)
            ? returnUrl
            : "/admin/identity";

    public sealed class UnlockInputModel
    {
        public string Code { get; set; } = string.Empty;
    }
}
