using System.ComponentModel.DataAnnotations;
using Blogopedia.Contracts.Constants;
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
public sealed class RegisterModel(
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
            Input.AccountType = AccountTypes.Reader;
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
            using var activity = IdentityTelemetry.Source.StartActivity("user.page.register");
            ValidateAccountType();
            if (!ModelState.IsValid)
            {
                return this.Complete(Page());
            }

            var result = await accounts.RegisterAsync(
                new UserRegistrationInput
                {
                    Email = Input.Email,
                    Password = Input.Password,
                    AccountType = Input.AccountType
                },
                HttpContext.TraceIdentifier,
                (user, token) => Url.Page(
                    "/Account/ConfirmEmail",
                    pageHandler: null,
                    values: new { area = "User", userId = user.Id, token, rid = authReturn.CurrentRid(HttpContext) },
                    protocol: Request.Scheme) ?? string.Empty,
                cancellationToken);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(result.Field ?? string.Empty, error);
                }

                return this.Complete(Page());
            }

            Submitted = true;
            return this.Complete(Page(), completedMessage: "Check your email to confirm the account.");
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private void ValidateAccountType()
    {
        if (!string.Equals(Input.AccountType, AccountTypes.Author, StringComparison.Ordinal)
            && !string.Equals(Input.AccountType, AccountTypes.Reader, StringComparison.Ordinal))
        {
            ModelState.AddModelError("Input.AccountType", "Choose Reader or Author.");
        }
    }

    public sealed class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        public string AccountType { get; set; } = AccountTypes.Reader;
    }
}
