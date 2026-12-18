using System.ComponentModel.DataAnnotations;
using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Data;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Areas.Admin.Pages.Account.Manage;

[Authorize(Policy = AdminAuthorizationPolicies.AdminTenant)]
[SecurityHeaders]
public sealed class ChangePasswordModel(
    UserManager<AdminUser> userManager,
    AdminIdentityDbContext adminDb,
    AdminSignInService signInService,
    AdminSecurityCodeService securityCodes,
    Serilog.ILogger logger) : PageModel
{
    [BindProperty]
    public CurrentPasswordInputModel CurrentInput { get; set; } = new();

    [BindProperty]
    public CodePasswordInputModel CodeInput { get; set; } = new();

    public string ActiveTab { get; private set; } = "current";

    public string MaskedEmail { get; private set; } = string.Empty;

    public bool HasVerifiedPhone { get; private set; }

    public string MaskedPhone { get; private set; } = string.Empty;

    public int ResendWaitSeconds { get; private set; }

    public string? StatusMessage { get; private set; }

    public bool Completed { get; private set; }

    public string? CompletedMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? method = null, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            ActiveTab = string.Equals(method, "code", StringComparison.OrdinalIgnoreCase) ? "code" : "current";
            await PopulateAsync(user, cancellationToken);
            return Page();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostCurrentPasswordAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            ActiveTab = "current";
            await PopulateAsync(user, cancellationToken);
            KeepOnlyPrefix(nameof(CurrentInput));

            if (!ModelState.IsValid)
            {
                return this.Complete(Page());
            }

            if (!await userManager.CheckPasswordAsync(user, CurrentInput.CurrentPassword))
            {
                await userManager.AccessFailedAsync(user);
                ModelState.AddModelError("CurrentInput.CurrentPassword", "Current password is incorrect.");
                logger.Here().Information("Admin password change rejected because current password was invalid for {AccountId}", user.Id);
                return this.Complete(Page());
            }

            var changeResult = await userManager.ChangePasswordAsync(
                user,
                CurrentInput.CurrentPassword,
                CurrentInput.NewPassword);
            if (!changeResult.Succeeded)
            {
                foreach (var error in changeResult.Errors)
                {
                    ModelState.AddModelError("CurrentInput.NewPassword", error.Description);
                }

                return this.Complete(Page());
            }

            user.PasswordChangedAt = DateTimeOffset.UtcNow;
            await userManager.UpdateAsync(user);
            await userManager.ResetAccessFailedCountAsync(user);
            await signInService.RefreshSecuritySessionAsync(
                HttpContext,
                user,
                AdminSecurityChanges.PasswordChanged,
                cancellationToken);

            logger.Here().Information("Admin password changed via current password for {AccountId}", user.Id);
            Completed = true;
            CompletedMessage = "Password updated. Your session has been refreshed.";
            return this.Complete(Page(), completedMessage: CompletedMessage);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostSendCodeAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            ActiveTab = "code";
            ModelState.Clear();
            await PopulateAsync(user, cancellationToken);

            var channel = string.Equals(CodeInput.Channel, AdminSecurityChannels.Sms, StringComparison.OrdinalIgnoreCase)
                ? AdminSecurityChannels.Sms
                : AdminSecurityChannels.Email;
            CodeInput.Channel = channel;

            if (channel == AdminSecurityChannels.Sms && !HasVerifiedPhone)
            {
                ModelState.AddModelError("CodeInput.Channel", "Verify a mobile phone number before requesting an SMS code.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            var issue = await securityCodes.IssueAsync(
                user,
                AdminSecurityPurposes.PasswordChange,
                channel,
                cancellationToken: cancellationToken);
            if (!issue.Succeeded)
            {
                var field = issue.ResendWaitSeconds > 0 ? "CodeInput.Code" : "CodeInput.Channel";
                ModelState.AddModelError(field, issue.Error ?? "Could not issue verification code.");
                ResendWaitSeconds = issue.ResendWaitSeconds;
                return this.Complete(Page(), retryAfterSeconds: issue.ResendWaitSeconds > 0 ? issue.ResendWaitSeconds : null);
            }

            ResendWaitSeconds = issue.ResendWaitSeconds;
            StatusMessage = $"A verification code was sent to {issue.MaskedDestination}.";
            return this.Complete(Page(), statusMessage: StatusMessage, retryAfterSeconds: ResendWaitSeconds);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostVerifyCodeAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            ActiveTab = "code";
            KeepOnlyPrefix(nameof(CodeInput));
            await PopulateAsync(user, cancellationToken);

            if (!ModelState.IsValid)
            {
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            foreach (var validator in userManager.PasswordValidators)
            {
                var validation = await validator.ValidateAsync(userManager, user, CodeInput.NewPassword);
                if (!validation.Succeeded)
                {
                    foreach (var error in validation.Errors)
                    {
                        ModelState.AddModelError("CodeInput.NewPassword", error.Description);
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            var verify = await securityCodes.VerifyAsync(
                user,
                AdminSecurityPurposes.PasswordChange,
                CodeInput.Code,
                cancellationToken: cancellationToken);
            if (!verify.IsValid)
            {
                await userManager.AccessFailedAsync(user);
                ModelState.AddModelError("CodeInput.Code", verify.Error ?? "Invalid verification code.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            await using var transaction = await adminDb.Database.BeginTransactionAsync(cancellationToken);
            if (await userManager.HasPasswordAsync(user))
            {
                var removed = await userManager.RemovePasswordAsync(user);
                if (!removed.Succeeded)
                {
                    foreach (var error in removed.Errors)
                    {
                        ModelState.AddModelError("CodeInput.NewPassword", error.Description);
                    }

                    return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
                }
            }

            var added = await userManager.AddPasswordAsync(user, CodeInput.NewPassword);
            if (!added.Succeeded)
            {
                foreach (var error in added.Errors)
                {
                    ModelState.AddModelError("CodeInput.NewPassword", error.Description);
                }

                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            user.PasswordChangedAt = DateTimeOffset.UtcNow;
            await userManager.UpdateAsync(user);
            await transaction.CommitAsync(cancellationToken);

            await userManager.ResetAccessFailedCountAsync(user);
            await signInService.RefreshSecuritySessionAsync(
                HttpContext,
                user,
                AdminSecurityChanges.PasswordChanged,
                cancellationToken);

            logger.Here().Information("Admin password changed via verification code for {AccountId}", user.Id);
            Completed = true;
            CompletedMessage = "Password updated. Your session has been refreshed.";
            return this.Complete(Page(), completedMessage: CompletedMessage);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task PopulateAsync(AdminUser user, CancellationToken cancellationToken)
    {
        MaskedEmail = AdminSecurityCodeService.MaskEmail(user.Email);
        HasVerifiedPhone = user.PhoneNumberConfirmed && !string.IsNullOrWhiteSpace(user.PhoneNumber);
        MaskedPhone = HasVerifiedPhone ? AdminSecurityCodeService.MaskPhone(user.PhoneNumber) : string.Empty;
        ResendWaitSeconds = await securityCodes.GetResendWaitSecondsAsync(
            user,
            AdminSecurityPurposes.PasswordChange,
            cancellationToken);
        if (string.IsNullOrWhiteSpace(CodeInput.Channel))
        {
            CodeInput.Channel = AdminSecurityChannels.Email;
        }
    }

    private void KeepOnlyPrefix(string prefix)
    {
        foreach (var key in ModelState.Keys
                     .Where(key => !key.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase))
                     .ToList())
        {
            ModelState.Remove(key);
        }
    }

    public sealed class CurrentPasswordInputModel
    {
        [Required]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string NewPassword { get; set; } = string.Empty;

        [Required]
        [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public sealed class CodePasswordInputModel
    {
        public string Channel { get; set; } = AdminSecurityChannels.Email;

        [Required]
        public string Code { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string NewPassword { get; set; } = string.Empty;

        [Required]
        [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
