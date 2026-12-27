using System.ComponentModel.DataAnnotations;
using Blogopedia.Observability;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Areas.User.Pages.Account;

[AllowAnonymous]
[SecurityHeaders]
public sealed class ResendConfirmationModel(
    UserAccountService accounts,
    UserAuthReturnService authReturn,
    Serilog.ILogger logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool Submitted { get; private set; }

    public int ResendWaitSeconds { get; private set; }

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
            if (!ModelState.IsValid)
            {
                return this.Complete(Page());
            }

            var result = await accounts.ResendConfirmationAsync(
                Input.Email,
                HttpContext.TraceIdentifier,
                (user, token) => Url.Page(
                    "/Account/ConfirmEmail",
                    pageHandler: null,
                    values: new { area = "User", userId = user.Id, token, rid = authReturn.CurrentRid(HttpContext) },
                    protocol: Request.Scheme) ?? string.Empty,
                cancellationToken);

            if (!result.Succeeded)
            {
                ResendWaitSeconds = result.ResendWaitSeconds;
                ModelState.AddModelError("Input.Email", result.Error ?? "Wait before requesting another confirmation email.");
                return this.Complete(Page(), retryAfterSeconds: result.ResendWaitSeconds);
            }

            Submitted = true;
            ResendWaitSeconds = result.ResendWaitSeconds;
            return this.Complete(
                Page(),
                completedMessage: "If the account still needs confirmation, a new link was issued.",
                retryAfterSeconds: ResendWaitSeconds);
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
