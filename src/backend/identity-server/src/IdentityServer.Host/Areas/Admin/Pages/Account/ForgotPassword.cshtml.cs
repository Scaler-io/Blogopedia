using Blogopedia.Observability;
using IdentityServer.Host.Pages;
using System.ComponentModel.DataAnnotations;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Telemetry;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;

namespace IdentityServer.Host.Areas.Admin.Pages.Account;

[AllowAnonymous]
[SecurityHeaders]
public sealed class ForgotPasswordModel(
    UserManager<AdminUser> userManager,
    IHostEnvironment environment,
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

    public async Task<IActionResult> OnPostAsync()
    {
        logger.Here().MethodEntered();
        try
        {
            using var activity = IdentityTelemetry.Source.StartActivity("admin.page.forgot-password");
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = await userManager.FindByEmailAsync(Input.Email);
            if (user is { IsActive: true })
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                var resetUrl = Url.Page(
                    "/Account/ResetPassword",
                    pageHandler: null,
                    values: new { userId = user.Id, token = encodedToken },
                    protocol: Request.Scheme);

                logger.Here().Information(
                    "Admin forgot-password requested for {AccountId}. Email notification publishing is deferred",
                    user.Id);

                if (environment.IsDevelopment())
                {
                    logger.Here().Information("Development admin password reset URL for {AccountId}: {ResetUrl}", user.Id, resetUrl);
                }
            }
            else
            {
                logger.Here().Information("Admin forgot-password requested for an unknown or inactive email");
            }

            Submitted = true;
            return Page();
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
