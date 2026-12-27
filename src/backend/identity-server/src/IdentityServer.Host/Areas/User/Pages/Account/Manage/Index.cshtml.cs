using System.Globalization;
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

namespace IdentityServer.Host.Areas.User.Pages.Account.Manage;

[Authorize(Policy = UserAuthorizationPolicies.UserTenant)]
[SecurityHeaders]
public sealed class IndexModel(
    UserManager<UserUser> userManager,
    UserSignInService signInService,
    UserSecurityCodeService securityCodes,
    Serilog.ILogger logger) : PageModel
{
    public string DisplayName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string AccountStatus { get; private set; } = string.Empty;
    public string AccountType { get; private set; } = string.Empty;
    public IReadOnlyList<string> Roles { get; private set; } = [];
    public string LastLoginText { get; private set; } = "Current session";
    public string PasswordChangedText { get; private set; } = "Set at registration";
    public string? PhoneNumber { get; private set; }
    public bool PhoneNumberConfirmed { get; private set; }
    public string? PendingPhone { get; private set; }
    public bool TwoFactorEnabled { get; private set; }
    public string TwoFactorChannelLabel { get; private set; } = "Email";
    public string TwoFactorDestination { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedUserAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            DisplayName = user.DisplayName;
            Email = user.Email ?? string.Empty;
            AccountStatus = user.AccountStatus;
            AccountType = user.AccountType;
            PhoneNumber = user.PhoneNumber;
            PhoneNumberConfirmed = user.PhoneNumberConfirmed && !string.IsNullOrWhiteSpace(user.PhoneNumber);
            PendingPhone = await securityCodes.GetPendingPhoneAsync(user);
            TwoFactorEnabled = user.TwoFactorEnabled;
            var activeChannel = user.TwoFactorChannel == AdminSecurityChannels.Sms && PhoneNumberConfirmed
                ? AdminSecurityChannels.Sms
                : AdminSecurityChannels.Email;
            TwoFactorChannelLabel = activeChannel == AdminSecurityChannels.Sms ? "SMS" : "Email";
            TwoFactorDestination = UserSecurityCodeService.MaskDestination(user, activeChannel);
            Roles = (await userManager.GetRolesAsync(user)).ToList();
            if (user.LastLoginAt.HasValue)
            {
                LastLoginText = user.LastLoginAt.Value.ToUniversalTime().ToString("dd MMM yyyy, HH:mm 'UTC'", CultureInfo.InvariantCulture);
            }

            if (user.PasswordChangedAt.HasValue)
            {
                PasswordChangedText = user.PasswordChangedAt.Value.ToUniversalTime().ToString("dd MMM yyyy, HH:mm 'UTC'", CultureInfo.InvariantCulture);
            }

            return Page();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
