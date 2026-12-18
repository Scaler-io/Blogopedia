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

namespace IdentityServer.Host.Areas.Admin.Pages.Account.Manage;

[Authorize(Policy = AdminAuthorizationPolicies.AdminTenant)]
[SecurityHeaders]
public sealed class IndexModel(
    UserManager<AdminUser> userManager,
    AdminSignInService signInService,
    AdminSecurityCodeService securityCodes,
    Serilog.ILogger logger) : PageModel
{
    public string DisplayName { get; private set; } = string.Empty;

    public string UserName { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string? PhoneNumber { get; private set; }

    public bool PhoneNumberConfirmed { get; private set; }

    public string? PendingPhone { get; private set; }

    public bool TwoFactorEnabled { get; private set; }

    public string TwoFactorChannelLabel { get; private set; } = "Email";

    public string TwoFactorDestination { get; private set; } = string.Empty;

    public IReadOnlyList<string> Roles { get; private set; } = [];

    public string LastLoginText { get; private set; } = "Current session";

    public string PasswordChangedText { get; private set; } = "Set at provisioning";

    public async Task<IActionResult> OnGetAsync()
    {
        logger.Here().MethodEntered();
        try
        {
            var user = await signInService.GetAuthenticatedAdminAsync(User);
            if (user is null)
            {
                return Challenge();
            }

            DisplayName = string.IsNullOrWhiteSpace(user.DisplayName)
                ? user.UserName ?? user.Email ?? user.Id
                : user.DisplayName;
            UserName = user.UserName ?? string.Empty;
            Email = user.Email ?? string.Empty;
            PhoneNumber = user.PhoneNumber;
            PhoneNumberConfirmed = user.PhoneNumberConfirmed && !string.IsNullOrWhiteSpace(user.PhoneNumber);
            PendingPhone = await securityCodes.GetPendingPhoneAsync(user);
            TwoFactorEnabled = user.TwoFactorEnabled;

            var activeChannel = user.TwoFactorChannel == AdminSecurityChannels.Sms && PhoneNumberConfirmed
                ? AdminSecurityChannels.Sms
                : AdminSecurityChannels.Email;
            TwoFactorChannelLabel = activeChannel == AdminSecurityChannels.Sms ? "SMS" : "Email";
            TwoFactorDestination = AdminSecurityCodeService.MaskDestination(user, activeChannel);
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
