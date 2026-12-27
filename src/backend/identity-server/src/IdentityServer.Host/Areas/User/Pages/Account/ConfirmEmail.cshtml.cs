using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using IdentityServer.Host.Pages;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Areas.User.Pages.Account;

[AllowAnonymous]
[SecurityHeaders]
public sealed class ConfirmEmailModel(UserAccountService accounts, Serilog.ILogger logger) : PageModel
{
    public bool Succeeded { get; private set; }

    public string Message { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(string? userId, string? token, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            {
                Message = "The confirmation link is invalid or expired.";
                return Page();
            }

            var result = await accounts.ConfirmEmailAsync(userId, token, HttpContext.TraceIdentifier, cancellationToken);
            Succeeded = result.Succeeded;
            Message = result.Succeeded
                ? result.AccountStatus == AccountStatuses.PendingApproval
                    ? "Email confirmed. This Author account is awaiting review."
                    : "Email confirmed. You can sign in now."
                : result.Error ?? "The confirmation link is invalid or expired.";
            return Page();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
