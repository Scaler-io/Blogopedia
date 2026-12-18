using Blogopedia.Observability;
using IdentityServer.Host.Pages;
using System.ComponentModel.DataAnnotations;
using IdentityServer.Host.Services;
using IdentityServer.Host.Telemetry;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Areas.Admin.Pages.Account;

[AllowAnonymous]
[SecurityHeaders]
public sealed class LoginModel(
    AdminSignInService signInService,
    AdminTwoFactorCodeService twoFactorCodes,
    Serilog.ILogger logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IActionResult OnGet(string? returnUrl)
    {
        logger.Here().MethodEntered();
        try
        {
            Input = new InputModel { ReturnUrl = returnUrl };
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
            using var activity = IdentityTelemetry.Source.StartActivity("admin.page.login");
            if (!ModelState.IsValid)
            {
                return this.Complete(Page());
            }

            var result = await signInService.CheckPasswordAsync(Input.Username, Input.Password, cancellationToken);
            if (!result.Succeeded || result.User is null)
            {
                ModelState.AddModelError("Input.Password", result.Error ?? "Invalid username or password");
                return this.Complete(Page());
            }

            logger.Here().Information("Admin login requires 2FA for {AccountId}", result.User.Id);
            await twoFactorCodes.IssueAndShareAsync(result.User, cancellationToken);
            return this.Complete(RedirectToPage("/Account/LoginWith2fa", new { returnUrl = Input.ReturnUrl, rememberLogin = Input.RememberLogin }));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public sealed class InputModel
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        public bool RememberLogin { get; set; }

        public string? ReturnUrl { get; set; }
    }
}
