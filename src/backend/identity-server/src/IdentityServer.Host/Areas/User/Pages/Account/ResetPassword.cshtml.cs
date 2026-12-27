using System.ComponentModel.DataAnnotations;
using System.Text;
using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Telemetry;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace IdentityServer.Host.Areas.User.Pages.Account;

[AllowAnonymous]
[SecurityHeaders]
public sealed class ResetPasswordModel(UserManager<UserUser> userManager, Serilog.ILogger logger) : PageModel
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
                if (User.Identity?.IsAuthenticated == true && User.HasClaim(ClaimNames.Tenant, Tenants.User))
                {
                    return Redirect("/user/account/manage/change-password");
                }

                return Redirect("/user/account/forgot-password");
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
            using var activity = IdentityTelemetry.Source.StartActivity("user.page.reset-password");
            if (!ModelState.IsValid)
            {
                return this.Complete(Page());
            }

            var user = await userManager.FindByIdAsync(Input.UserId);
            if (user is null || user.AccountStatus == AccountStatuses.Deactivated)
            {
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

                return this.Complete(Page());
            }

            user.PasswordChangedAt = DateTimeOffset.UtcNow;
            await userManager.UpdateAsync(user);
            logger.Here().Information("User password reset completed for {AccountId}", user.Id);
            Completed = true;
            return this.Complete(Page(), completedMessage: "Password updated. Sign in again.");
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
