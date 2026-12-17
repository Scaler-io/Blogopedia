using Blogopedia.Observability;
using IdentityServer.Host.Pages;
using System.ComponentModel.DataAnnotations;
using Duende.IdentityServer.Services;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Services;
using IdentityServer.Host.Telemetry;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Areas.Admin.Pages.Account;

[AllowAnonymous]
[SecurityHeaders]
public sealed class LoginWith2faModel(
    SignInManager<AdminUser> signInManager,
    UserManager<AdminUser> userManager,
    AdminSignInService signInService,
    AdminTwoFactorCodeService twoFactorCodes,
    IIdentityServerInteractionService interaction,
    Serilog.ILogger logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? StatusMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? returnUrl, bool rememberLogin)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user is null)
            {
                return RedirectToPage("/Account/Login", new { returnUrl });
            }

            Input = new InputModel { ReturnUrl = returnUrl, RememberLogin = rememberLogin };
            StatusMessage = TempData["TwoFactorStatus"] as string;
            return Page();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            using var activity = IdentityTelemetry.Source.StartActivity("admin.page.2fa");
            var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user is null)
            {
                return RedirectToPage("/Account/Login", new { returnUrl = Input.ReturnUrl });
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var code = Input.Code.Replace(" ", string.Empty, StringComparison.Ordinal);
            var valid = await twoFactorCodes.VerifyAsync(user, code, cancellationToken);
            if (!valid)
            {
                await userManager.AccessFailedAsync(user);
                logger.Here().Information("Admin 2FA challenge failed for {AccountId}", user.Id);
                ModelState.AddModelError(string.Empty, "Invalid verification code");
                return Page();
            }

            await userManager.ResetAccessFailedCountAsync(user);
            await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            await signInService.CompleteSignInAsync(HttpContext, user, Input.RememberLogin, cancellationToken);
            logger.Here().Information("Admin 2FA challenge succeeded for {AccountId}", user.Id);
            return await CompleteReturnUrlAsync(Input.ReturnUrl);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostResendAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
            if (user is null)
            {
                return RedirectToPage("/Account/Login", new { returnUrl = Input.ReturnUrl });
            }

            await twoFactorCodes.IssueAndShareAsync(user, cancellationToken);
            TempData["TwoFactorStatus"] = "A new verification code was issued.";
            logger.Here().Information("Admin 2FA code resent for {AccountId}", user.Id);
            return RedirectToPage("/Account/LoginWith2fa", new { returnUrl = Input.ReturnUrl, rememberLogin = Input.RememberLogin });
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task<IActionResult> CompleteReturnUrlAsync(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && interaction.IsValidReturnUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl!);
        }

        return Redirect("~/");
    }

    public sealed class InputModel
    {
        [Required]
        public string Code { get; set; } = string.Empty;

        public bool RememberLogin { get; set; }

        public string? ReturnUrl { get; set; }
    }
}
