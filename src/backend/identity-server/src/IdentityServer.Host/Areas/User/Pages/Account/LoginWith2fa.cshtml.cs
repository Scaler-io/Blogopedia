using System.ComponentModel.DataAnnotations;
using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using Duende.IdentityServer.Services;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using IdentityServer.Host.Telemetry;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Areas.User.Pages.Account;

[AllowAnonymous]
[SecurityHeaders]
public sealed class LoginWith2faModel(
    UserManager<UserUser> userManager,
    UserSignInService signInService,
    UserTwoFactorCodeService twoFactorCodes,
    UserSecurityCodeService securityCodes,
    IIdentityServerInteractionService interaction,
    UserAuthReturnService authReturn,
    Serilog.ILogger logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? StatusMessage { get; private set; }

    public int ResendWaitSeconds { get; private set; }

    public string MaskedDestination { get; private set; } = string.Empty;

    public string DeliveryChannel { get; private set; } = AdminSecurityChannels.Email;

    public async Task<IActionResult> OnGetAsync(string? returnUrl, bool rememberLogin)
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetTwoFactorUserAsync(HttpContext);
            if (user is null)
            {
                return RedirectToPage("/Account/Login", new { returnUrl, rid = authReturn.CurrentRid(HttpContext) });
            }

            Input = new InputModel { ReturnUrl = returnUrl, RememberLogin = rememberLogin };
            StatusMessage = TempData["TwoFactorStatus"] as string;
            PopulateDestination(user);
            ResendWaitSeconds = await twoFactorCodes.GetResendWaitSecondsAsync(user);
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
            using var activity = IdentityTelemetry.Source.StartActivity("user.page.2fa");
            var user = await signInService.GetTwoFactorUserAsync(HttpContext);
            if (user is null)
            {
                return this.Complete(RedirectToPage("/Account/Login", new { returnUrl = Input.ReturnUrl, rid = authReturn.CurrentRid(HttpContext) }));
            }

            PopulateDestination(user);
            ResendWaitSeconds = await twoFactorCodes.GetResendWaitSecondsAsync(user, cancellationToken);
            if (!ModelState.IsValid)
            {
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            var code = Input.Code.Replace(" ", string.Empty, StringComparison.Ordinal);
            var verifyResult = await securityCodes.VerifyAsync(
                user,
                AdminSecurityPurposes.Login,
                code,
                cancellationToken: cancellationToken);
            if (!verifyResult.IsValid)
            {
                await userManager.AccessFailedAsync(user);
                logger.Here().Information("User 2FA challenge failed for {AccountId}", user.Id);
                ModelState.AddModelError("Input.Code", verifyResult.Error ?? "Invalid verification code");
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            await userManager.ResetAccessFailedCountAsync(user);
            await signInService.CompleteSignInAsync(HttpContext, user, Input.RememberLogin, Input.ReturnUrl, cancellationToken);
            logger.Here().Information("User 2FA challenge succeeded for {AccountId}", user.Id);
            var destination = await authReturn.ResolveLoginRedirectAsync(
                HttpContext,
                interaction,
                Input.ReturnUrl,
                cancellationToken);
            return this.Complete(Redirect(destination));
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
            var user = await signInService.GetTwoFactorUserAsync(HttpContext);
            if (user is null)
            {
                return this.Complete(RedirectToPage("/Account/Login", new { returnUrl = Input.ReturnUrl, rid = authReturn.CurrentRid(HttpContext) }));
            }

            PopulateDestination(user);
            ModelState.Remove("Input.Code");
            ModelState.Remove("Code");
            ResendWaitSeconds = await twoFactorCodes.GetResendWaitSecondsAsync(user, cancellationToken);
            if (ResendWaitSeconds > 0)
            {
                ModelState.AddModelError("Input.Code", $"You can resend the code in {ResendWaitSeconds} seconds.");
                logger.Here().Information("User 2FA resend blocked for {AccountId} for {WaitSeconds} seconds", user.Id, ResendWaitSeconds);
                return this.Complete(Page(), retryAfterSeconds: ResendWaitSeconds);
            }

            await twoFactorCodes.IssueAndShareAsync(user, cancellationToken);
            TempData["TwoFactorStatus"] = "A new verification code was issued.";
            logger.Here().Information("User 2FA code resent for {AccountId}", user.Id);
            ResendWaitSeconds = (int)UserTwoFactorCodeService.ResendCooldown.TotalSeconds;
            if (AuthFormResults.IsAjax(Request))
            {
                return this.Complete(
                    Page(),
                    statusMessage: "A new verification code was issued.",
                    retryAfterSeconds: ResendWaitSeconds);
            }

            return RedirectToPage("/Account/LoginWith2fa", new
            {
                returnUrl = Input.ReturnUrl,
                rememberLogin = Input.RememberLogin,
                rid = authReturn.CurrentRid(HttpContext)
            });
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private void PopulateDestination(UserUser user)
    {
        DeliveryChannel = user.TwoFactorChannel == AdminSecurityChannels.Sms
            && user.PhoneNumberConfirmed
            && !string.IsNullOrWhiteSpace(user.PhoneNumber)
                ? AdminSecurityChannels.Sms
                : AdminSecurityChannels.Email;
        MaskedDestination = UserSecurityCodeService.MaskDestination(user, DeliveryChannel);
    }

    public sealed class InputModel
    {
        [Required]
        public string Code { get; set; } = string.Empty;

        public bool RememberLogin { get; set; }

        public string? ReturnUrl { get; set; }
    }
}
