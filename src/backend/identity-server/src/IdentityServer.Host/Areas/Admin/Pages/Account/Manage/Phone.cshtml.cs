using System.ComponentModel.DataAnnotations;
using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using IdentityServer.Host.Configuration;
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
public sealed class PhoneModel(
    UserManager<AdminUser> userManager,
    AdminSignInService signInService,
    AdminSecurityCodeService securityCodes,
    Serilog.ILogger logger) : PageModel
{
    [BindProperty]
    public SendPhoneCodeInputModel SendInput { get; set; } = new();

    [BindProperty]
    public VerifyPhoneInputModel VerifyInput { get; set; } = new();

    public string? CurrentPhone { get; private set; }

    public bool PhoneConfirmed { get; private set; }

    public string? PendingPhone { get; private set; }

    public int ResendWaitSeconds { get; private set; }

    public string? StatusMessage { get; private set; }

    public bool Completed { get; private set; }

    public string? CompletedMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            await PopulateAsync(user, cancellationToken);
            if (string.IsNullOrWhiteSpace(SendInput.PhoneNumber))
            {
                SendInput.PhoneNumber = PendingPhone ?? CurrentPhone ?? string.Empty;
            }

            return Page();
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

            ModelState.Clear();
            await PopulateAsync(user, cancellationToken);

            var normalized = AdminSecurityCodeService.NormalizePhone(SendInput.PhoneNumber ?? string.Empty);
            SendInput.PhoneNumber = normalized;
            if (!AdminSecurityCodeService.IsValidE164Phone(normalized))
            {
                ModelState.AddModelError(
                    "SendInput.PhoneNumber",
                    "Enter a mobile number in E.164 format, for example +61412345678.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            if (ResendWaitSeconds > 0)
            {
                ModelState.AddModelError(
                    "SendInput.PhoneNumber",
                    $"You can resend the code in {ResendWaitSeconds} seconds.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            await securityCodes.SetPendingPhoneAsync(user, normalized);
            PendingPhone = normalized;

            var issue = await securityCodes.IssueAsync(
                user,
                AdminSecurityPurposes.PhoneVerify,
                AdminSecurityChannels.Sms,
                targetOverride: normalized,
                contextData: normalized,
                cancellationToken: cancellationToken);
            if (!issue.Succeeded)
            {
                ModelState.AddModelError("SendInput.PhoneNumber", issue.Error ?? "Could not send SMS verification code.");
                ResendWaitSeconds = issue.ResendWaitSeconds;
                return this.Complete(Page(), retryAfterSeconds: issue.ResendWaitSeconds > 0 ? issue.ResendWaitSeconds : null);
            }

            ResendWaitSeconds = issue.ResendWaitSeconds;
            StatusMessage = $"Verification code sent to {issue.MaskedDestination}.";
            logger.Here().Information("Admin phone verification code issued for {AccountId}", user.Id);
            return this.Complete(Page(), statusMessage: StatusMessage, retryAfterSeconds: ResendWaitSeconds);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostVerifyAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            KeepOnlyPrefix(nameof(VerifyInput));
            await PopulateAsync(user, cancellationToken);

            if (!ModelState.IsValid)
            {
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            if (string.IsNullOrWhiteSpace(PendingPhone))
            {
                ModelState.AddModelError(
                    "VerifyInput.Code",
                    "Enter a mobile number and request a verification code first.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            var verify = await securityCodes.VerifyAsync(
                user,
                AdminSecurityPurposes.PhoneVerify,
                VerifyInput.Code,
                expectedContext: PendingPhone,
                cancellationToken: cancellationToken);
            if (!verify.IsValid)
            {
                ModelState.AddModelError("VerifyInput.Code", verify.Error ?? "Invalid verification code.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            var setResult = await userManager.SetPhoneNumberAsync(user, PendingPhone);
            if (!setResult.Succeeded)
            {
                foreach (var error in setResult.Errors)
                {
                    ModelState.AddModelError("VerifyInput.Code", error.Description);
                }

                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            user.PhoneNumberConfirmed = true;
            await userManager.UpdateAsync(user);
            await securityCodes.ClearPendingPhoneAsync(user);
            await signInService.RefreshSecuritySessionAsync(
                HttpContext,
                user,
                AdminSecurityChanges.PhoneVerified,
                cancellationToken);

            CurrentPhone = PendingPhone;
            PhoneConfirmed = true;
            Completed = true;
            CompletedMessage = $"Mobile number {AdminSecurityCodeService.MaskPhone(PendingPhone)} verified and saved.";
            PendingPhone = null;
            logger.Here().Information("Admin mobile phone verified for {AccountId}", user.Id);
            return this.Complete(Page(), completedMessage: CompletedMessage);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task PopulateAsync(AdminUser user, CancellationToken cancellationToken)
    {
        CurrentPhone = user.PhoneNumber;
        PhoneConfirmed = user.PhoneNumberConfirmed && !string.IsNullOrWhiteSpace(user.PhoneNumber);
        PendingPhone = await securityCodes.GetPendingPhoneAsync(user);
        ResendWaitSeconds = await securityCodes.GetResendWaitSecondsAsync(
            user,
            AdminSecurityPurposes.PhoneVerify,
            cancellationToken);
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

    public sealed class SendPhoneCodeInputModel
    {
        [Required]
        public string PhoneNumber { get; set; } = string.Empty;
    }

    public sealed class VerifyPhoneInputModel
    {
        [Required]
        public string Code { get; set; } = string.Empty;
    }
}
