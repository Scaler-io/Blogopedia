using Blogopedia.Observability;
using Duende.IdentityServer.Events;
using Duende.IdentityServer.Extensions;
using Duende.IdentityServer.Services;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Telemetry;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Areas.User.Pages.Account;

[AllowAnonymous]
[SecurityHeaders]
public sealed class LogoutModel(
    IIdentityServerInteractionService interaction,
    IEventService events,
    IdentityServer.Host.Services.AccountReturnService accountReturn,
    IdentityServer.Host.Services.UserAuthReturnService userAuthReturn,
    Serilog.ILogger logger) : PageModel
{
    [BindProperty]
    public string? LogoutId { get; set; }

    public bool ShowPrompt { get; private set; } = true;

    public string? PostLogoutRedirectUri { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? logoutId, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            LogoutId = logoutId;
            var context = await interaction.GetLogoutContextAsync(logoutId, cancellationToken);
            if (User.Identity?.IsAuthenticated != true || context?.ShowSignoutPrompt == false)
            {
                return await OnPostAsync(cancellationToken);
            }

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
            using var activity = IdentityTelemetry.Source.StartActivity("user.page.logout");
            if (User.Identity?.IsAuthenticated == true)
            {
                LogoutId ??= await interaction.CreateLogoutContextAsync(cancellationToken);
                await HttpContext.SignOutAsync(IdentityAuthenticationSchemes.User);
                await HttpContext.SignOutAsync(IdentityAuthenticationSchemes.UserTwoFactor);
                await events.RaiseAsync(new UserLogoutSuccessEvent(User.GetSubjectId(), User.GetDisplayName()), cancellationToken);
                accountReturn.Clear(HttpContext);
                userAuthReturn.Clear(HttpContext);
                logger.Here().Information("User logout completed for {AccountId}", User.GetSubjectId());
            }

            var context = await interaction.GetLogoutContextAsync(LogoutId, cancellationToken);
            ShowPrompt = false;
            PostLogoutRedirectUri = context?.PostLogoutRedirectUri;
            return Page();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
