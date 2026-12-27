using System.ComponentModel.DataAnnotations;
using Blogopedia.Observability;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Areas.User.Pages.Account.Manage;

[Authorize(Policy = UserAuthorizationPolicies.UserTenant)]
[SecurityHeaders]
public sealed class ChangePasswordModel(
    UserManager<UserUser> userManager,
    UserSignInService signInService,
    Serilog.ILogger logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool Completed { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedUserAsync(User);
            return user is null ? Challenge() : Page();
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
            var user = await signInService.GetAuthenticatedUserAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                return this.Complete(Page());
            }

            if (!await userManager.CheckPasswordAsync(user, Input.CurrentPassword))
            {
                await userManager.AccessFailedAsync(user);
                ModelState.AddModelError("Input.CurrentPassword", "Current password is incorrect.");
                return this.Complete(Page());
            }

            var changeResult = await userManager.ChangePasswordAsync(user, Input.CurrentPassword, Input.NewPassword);
            if (!changeResult.Succeeded)
            {
                foreach (var error in changeResult.Errors)
                {
                    ModelState.AddModelError("Input.NewPassword", error.Description);
                }

                return this.Complete(Page());
            }

            user.PasswordChangedAt = DateTimeOffset.UtcNow;
            await userManager.UpdateAsync(user);
            await userManager.ResetAccessFailedCountAsync(user);
            await signInService.RefreshSecuritySessionAsync(
                HttpContext,
                user,
                Blogopedia.Contracts.Constants.AdminSecurityChanges.PasswordChanged,
                cancellationToken);
            logger.Here().Information("User password changed for {AccountId}", user.Id);
            Completed = true;
            return this.Complete(Page(), completedMessage: "Password updated. Your session has been refreshed.");
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public sealed class InputModel
    {
        [Required]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string NewPassword { get; set; } = string.Empty;

        [Required]
        [Compare(nameof(NewPassword))]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
