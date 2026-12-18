using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using IdentityServer.Host.Pages;
using System.ComponentModel.DataAnnotations;
using System.Text;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Telemetry;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace IdentityServer.Host.Areas.Admin.Pages.Account;

[AllowAnonymous]
[SecurityHeaders]
public sealed class ResetPasswordModel(
    UserManager<AdminUser> userManager,
    Serilog.ILogger logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool Completed { get; private set; }

    public IActionResult OnGet(string? userId, string? token)
    {
        logger.Here().MethodEntered();
        try
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            {
                if (User.Identity?.IsAuthenticated == true
                    && User.HasClaim(ClaimNames.Tenant, Tenants.Admin))
                {
                    return Redirect("/admin/account/manage/change-password");
                }

                return RedirectToPage("/Account/ForgotPassword");
            }

            Input = new InputModel { UserId = userId, Token = token };
            return Page();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        logger.Here().MethodEntered();
        try
        {
            using var activity = IdentityTelemetry.Source.StartActivity("admin.page.reset-password");
            if (!ModelState.IsValid)
            {
                return this.Complete(Page());
            }

            var user = await userManager.FindByIdAsync(Input.UserId);
            if (user is null || !user.IsActive)
            {
                logger.Here().Information("Admin password reset rejected because the account is missing or inactive");
                ModelState.AddModelError(string.Empty, "The reset link is invalid or expired");
                return this.Complete(Page());
            }

            string decodedToken;
            try
            {
                decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(Input.Token));
            }
            catch (FormatException)
            {
                ModelState.AddModelError(string.Empty, "The reset link is invalid or expired");
                return this.Complete(Page());
            }

            var result = await userManager.ResetPasswordAsync(user, decodedToken, Input.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("Input.Password", error.Description);
                }

                logger.Here().Information("Admin password reset failed for {AccountId}", user.Id);
                return this.Complete(Page());
            }

            user.PasswordChangedAt = DateTimeOffset.UtcNow;
            await userManager.UpdateAsync(user);
            logger.Here().Information("Admin password reset completed for {AccountId}", user.Id);
            Completed = true;
            return this.Complete(Page(), completedMessage: "Password updated. Sign in again. Two-factor verification still applies.");
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public sealed class InputModel
    {
        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        public string Token { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
