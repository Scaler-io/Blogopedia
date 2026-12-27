using System.ComponentModel.DataAnnotations;
using Blogopedia.Observability;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using IdentityServer.Host.Telemetry;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Areas.User.Pages.Account;

[AllowAnonymous]
[SecurityHeaders]
public sealed class ForgotPasswordModel(
    UserAccountService accounts,
    UserAuthReturnService authReturn,
    Serilog.ILogger logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool Submitted { get; private set; }

    public IActionResult OnGet()
    {
        logger.Here().MethodEntered();
        try
        {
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
            using var activity = IdentityTelemetry.Source.StartActivity("user.page.forgot-password");
            if (!ModelState.IsValid)
            {
                return this.Complete(Page());
            }

            await accounts.RequestPasswordResetAsync(
                Input.Email,
                HttpContext.TraceIdentifier,
                (user, token) => Url.Page(
                    "/Account/ResetPassword",
                    pageHandler: null,
                    values: new { area = "User", userId = user.Id, token, rid = authReturn.CurrentRid(HttpContext) },
                    protocol: Request.Scheme) ?? string.Empty,
                cancellationToken);

            Submitted = true;
            return this.Complete(
                Page(),
                completedMessage: "If the account exists, a reset link was issued. Check Identity Server logs in Development.");
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public sealed class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}
