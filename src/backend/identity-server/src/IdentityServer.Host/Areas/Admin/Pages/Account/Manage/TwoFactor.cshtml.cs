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
public sealed class TwoFactorModel(
    UserManager<AdminUser> userManager,
    AdminSignInService signInService,
    AdminSecurityCodeService securityCodes,
    Serilog.ILogger logger) : PageModel
{
    [BindProperty]
    public EnableTwoFactorInputModel EnableInput { get; set; } = new();

    [BindProperty]
    public SwitchChannelInputModel SwitchInput { get; set; } = new();

    [BindProperty]
    public DisableTwoFactorInputModel DisableInput { get; set; } = new();

    public bool TwoFactorEnabled { get; private set; }

    public string ActiveChannel { get; private set; } = AdminSecurityChannels.Email;

    public string ActiveChannelLabel { get; private set; } = "Email";

    public string ActiveDestination { get; private set; } = string.Empty;

    public string AlternateChannel { get; private set; } = AdminSecurityChannels.Sms;

    public string AlternateChannelLabel { get; private set; } = "SMS";

    public string MaskedEmail { get; private set; } = string.Empty;

    public bool HasVerifiedPhone { get; private set; }

    public string MaskedPhone { get; private set; } = string.Empty;

    public string ActiveTab { get; private set; } = "channel";

    public int ResendWaitSeconds { get; private set; }

    public string? StatusMessage { get; private set; }

    public bool Completed { get; private set; }

    public string? CompletedMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? tab = null, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            ActiveTab = string.Equals(tab, "disable", StringComparison.OrdinalIgnoreCase) ? "disable" : "channel";
            await PopulateAsync(user, cancellationToken);
            return Page();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostSendEnableCodeAsync(CancellationToken cancellationToken)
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

            var channel = NormalizeChannel(EnableInput.Channel);
            EnableInput.Channel = channel;
            if (channel == AdminSecurityChannels.Sms && !HasVerifiedPhone)
            {
                ModelState.AddModelError("EnableInput.Channel", "Verify a mobile phone number before enabling SMS two-factor verification.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            var issue = await securityCodes.IssueAsync(
                user,
                AdminSecurityPurposes.TwoFactorToggle,
                channel,
                contextData: $"Enable:{channel}",
                cancellationToken: cancellationToken);
            if (!issue.Succeeded)
            {
                var field = issue.ResendWaitSeconds > 0 ? "EnableInput.Code" : "EnableInput.Channel";
                ModelState.AddModelError(field, issue.Error ?? "Could not issue verification code.");
                ResendWaitSeconds = issue.ResendWaitSeconds;
                return this.Complete(Page(), retryAfterSeconds: issue.ResendWaitSeconds > 0 ? issue.ResendWaitSeconds : null);
            }

            ResendWaitSeconds = issue.ResendWaitSeconds;
            StatusMessage = $"Verification code sent to {issue.MaskedDestination}.";
            return this.Complete(Page(), statusMessage: StatusMessage, retryAfterSeconds: ResendWaitSeconds);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostEnableAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            KeepOnlyPrefix(nameof(EnableInput));
            await PopulateAsync(user, cancellationToken);

            var channel = NormalizeChannel(EnableInput.Channel);
            EnableInput.Channel = channel;
            if (!ModelState.IsValid)
            {
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            if (channel == AdminSecurityChannels.Sms && !HasVerifiedPhone)
            {
                ModelState.AddModelError("EnableInput.Channel", "Verify a mobile phone number before enabling SMS two-factor verification.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            var verify = await securityCodes.VerifyAsync(
                user,
                AdminSecurityPurposes.TwoFactorToggle,
                EnableInput.Code,
                expectedContext: $"Enable:{channel}",
                cancellationToken: cancellationToken);
            if (!verify.IsValid)
            {
                ModelState.AddModelError("EnableInput.Code", verify.Error ?? "Invalid verification code.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            user.TwoFactorEnabled = true;
            user.TwoFactorChannel = channel;
            await userManager.UpdateAsync(user);
            await signInService.RefreshSecuritySessionAsync(
                HttpContext,
                user,
                AdminSecurityChanges.TwoFactorEnabled,
                cancellationToken);

            await PopulateAsync(user, cancellationToken);
            Completed = true;
            CompletedMessage = $"Two-factor verification enabled via {(channel == AdminSecurityChannels.Sms ? "SMS" : "Email")}.";
            logger.Here().Information("Admin 2FA enabled on channel {Channel} for {AccountId}", channel, user.Id);
            return this.Complete(Page(), completedMessage: CompletedMessage);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostSendSwitchCodeAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            ActiveTab = "channel";
            ModelState.Clear();
            await PopulateAsync(user, cancellationToken);

            var targetChannel = string.IsNullOrWhiteSpace(SwitchInput.Channel)
                ? AlternateChannel
                : NormalizeChannel(SwitchInput.Channel);
            SwitchInput.Channel = targetChannel;

            if (targetChannel == ActiveChannel)
            {
                ModelState.AddModelError("SwitchInput.Channel", $"{ActiveChannelLabel} is already your active two-factor channel.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            if (targetChannel == AdminSecurityChannels.Sms && !HasVerifiedPhone)
            {
                ModelState.AddModelError("SwitchInput.Channel", "Verify a mobile phone number before switching two-factor delivery to SMS.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            var issue = await securityCodes.IssueAsync(
                user,
                AdminSecurityPurposes.TwoFactorToggle,
                targetChannel,
                contextData: $"Switch:{targetChannel}",
                cancellationToken: cancellationToken);
            if (!issue.Succeeded)
            {
                var field = issue.ResendWaitSeconds > 0 ? "SwitchInput.Code" : "SwitchInput.Channel";
                ModelState.AddModelError(field, issue.Error ?? "Could not issue verification code.");
                ResendWaitSeconds = issue.ResendWaitSeconds;
                return this.Complete(Page(), retryAfterSeconds: issue.ResendWaitSeconds > 0 ? issue.ResendWaitSeconds : null);
            }

            ResendWaitSeconds = issue.ResendWaitSeconds;
            StatusMessage = $"Verification code sent to {issue.MaskedDestination}.";
            return this.Complete(Page(), statusMessage: StatusMessage, retryAfterSeconds: ResendWaitSeconds);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostSwitchChannelAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            ActiveTab = "channel";
            KeepOnlyPrefix(nameof(SwitchInput));
            await PopulateAsync(user, cancellationToken);

            var targetChannel = string.IsNullOrWhiteSpace(SwitchInput.Channel)
                ? AlternateChannel
                : NormalizeChannel(SwitchInput.Channel);
            SwitchInput.Channel = targetChannel;

            if (!ModelState.IsValid)
            {
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            if (targetChannel == AdminSecurityChannels.Sms && !HasVerifiedPhone)
            {
                ModelState.AddModelError("SwitchInput.Channel", "Verify a mobile phone number before switching two-factor delivery to SMS.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            var verify = await securityCodes.VerifyAsync(
                user,
                AdminSecurityPurposes.TwoFactorToggle,
                SwitchInput.Code,
                expectedContext: $"Switch:{targetChannel}",
                cancellationToken: cancellationToken);
            if (!verify.IsValid)
            {
                ModelState.AddModelError("SwitchInput.Code", verify.Error ?? "Invalid verification code.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            user.TwoFactorEnabled = true;
            user.TwoFactorChannel = targetChannel;
            await userManager.UpdateAsync(user);
            await signInService.RefreshSecuritySessionAsync(
                HttpContext,
                user,
                AdminSecurityChanges.TwoFactorChannelChanged,
                cancellationToken);

            await PopulateAsync(user, cancellationToken);
            Completed = true;
            CompletedMessage = $"Two-factor delivery channel switched to {(targetChannel == AdminSecurityChannels.Sms ? "SMS" : "Email")}.";
            logger.Here().Information("Admin 2FA channel switched to {Channel} for {AccountId}", targetChannel, user.Id);
            return this.Complete(Page(), completedMessage: CompletedMessage);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostSendDisableCodeAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            ActiveTab = "disable";
            ModelState.Clear();
            await PopulateAsync(user, cancellationToken);

            var issue = await securityCodes.IssueAsync(
                user,
                AdminSecurityPurposes.TwoFactorToggle,
                ActiveChannel,
                contextData: $"Disable:{ActiveChannel}",
                cancellationToken: cancellationToken);
            if (!issue.Succeeded)
            {
                ModelState.AddModelError("DisableInput.Code", issue.Error ?? "Could not issue verification code.");
                ResendWaitSeconds = issue.ResendWaitSeconds;
                return this.Complete(Page(), retryAfterSeconds: issue.ResendWaitSeconds > 0 ? issue.ResendWaitSeconds : null);
            }

            ResendWaitSeconds = issue.ResendWaitSeconds;
            StatusMessage = $"Verification code sent to {issue.MaskedDestination}.";
            return this.Complete(Page(), statusMessage: StatusMessage, retryAfterSeconds: ResendWaitSeconds);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IActionResult> OnPostDisableAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            ActiveTab = "disable";
            KeepOnlyPrefix(nameof(DisableInput));
            await PopulateAsync(user, cancellationToken);

            if (!ModelState.IsValid)
            {
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            if (!await userManager.CheckPasswordAsync(user, DisableInput.CurrentPassword))
            {
                await userManager.AccessFailedAsync(user);
                ModelState.AddModelError("DisableInput.CurrentPassword", "Current password is incorrect.");
                logger.Here().Information("Admin 2FA disable rejected because password was invalid for {AccountId}", user.Id);
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            var verify = await securityCodes.VerifyAsync(
                user,
                AdminSecurityPurposes.TwoFactorToggle,
                DisableInput.Code,
                expectedContext: $"Disable:{ActiveChannel}",
                cancellationToken: cancellationToken);
            if (!verify.IsValid)
            {
                await userManager.AccessFailedAsync(user);
                ModelState.AddModelError("DisableInput.Code", verify.Error ?? "Invalid verification code.");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            user.TwoFactorEnabled = false;
            await userManager.UpdateAsync(user);
            await userManager.ResetAccessFailedCountAsync(user);
            await signInService.RefreshSecuritySessionAsync(
                HttpContext,
                user,
                AdminSecurityChanges.TwoFactorDisabled,
                cancellationToken);

            await PopulateAsync(user, cancellationToken);
            Completed = true;
            CompletedMessage = "Two-factor verification has been disabled for your account.";
            logger.Here().Information("Admin 2FA disabled for {AccountId}", user.Id);
            return this.Complete(Page(), completedMessage: CompletedMessage);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task PopulateAsync(AdminUser user, CancellationToken cancellationToken)
    {
        TwoFactorEnabled = user.TwoFactorEnabled;
        HasVerifiedPhone = user.PhoneNumberConfirmed && !string.IsNullOrWhiteSpace(user.PhoneNumber);
        MaskedEmail = AdminSecurityCodeService.MaskEmail(user.Email);
        MaskedPhone = HasVerifiedPhone ? AdminSecurityCodeService.MaskPhone(user.PhoneNumber) : string.Empty;

        ActiveChannel = user.TwoFactorChannel == AdminSecurityChannels.Sms && HasVerifiedPhone
            ? AdminSecurityChannels.Sms
            : AdminSecurityChannels.Email;
        ActiveChannelLabel = ActiveChannel == AdminSecurityChannels.Sms ? "SMS" : "Email";
        ActiveDestination = AdminSecurityCodeService.MaskDestination(user, ActiveChannel);

        AlternateChannel = ActiveChannel == AdminSecurityChannels.Email
            ? AdminSecurityChannels.Sms
            : AdminSecurityChannels.Email;
        AlternateChannelLabel = AlternateChannel == AdminSecurityChannels.Sms ? "SMS" : "Email";

        if (string.IsNullOrWhiteSpace(EnableInput.Channel))
        {
            EnableInput.Channel = ActiveChannel;
        }

        if (string.IsNullOrWhiteSpace(SwitchInput.Channel))
        {
            SwitchInput.Channel = AlternateChannel;
        }

        ResendWaitSeconds = await securityCodes.GetResendWaitSecondsAsync(
            user,
            AdminSecurityPurposes.TwoFactorToggle,
            cancellationToken);
    }

    private static string NormalizeChannel(string? channel) =>
        string.Equals(channel, AdminSecurityChannels.Sms, StringComparison.OrdinalIgnoreCase)
            ? AdminSecurityChannels.Sms
            : AdminSecurityChannels.Email;

    private void KeepOnlyPrefix(string prefix)
    {
        foreach (var key in ModelState.Keys
                     .Where(key => !key.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase))
                     .ToList())
        {
            ModelState.Remove(key);
        }
    }

    public sealed class EnableTwoFactorInputModel
    {
        public string Channel { get; set; } = AdminSecurityChannels.Email;

        [Required]
        public string Code { get; set; } = string.Empty;
    }

    public sealed class SwitchChannelInputModel
    {
        public string Channel { get; set; } = string.Empty;

        [Required]
        public string Code { get; set; } = string.Empty;
    }

    public sealed class DisableTwoFactorInputModel
    {
        [Required]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        public string Code { get; set; } = string.Empty;
    }
}
