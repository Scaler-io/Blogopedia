using Blogopedia.Observability;
using Duende.IdentityServer.Models;
using Duende.IdentityServer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Pages.Ciba;

[AllowAnonymous]
[SecurityHeaders]
public class IndexModel : PageModel
{
    public BackchannelUserLoginRequest LoginRequest { get; set; } = default!;

    private readonly IBackchannelAuthenticationInteractionService _backchannelAuthenticationInteraction;
    private readonly Serilog.ILogger _logger;

    public IndexModel(IBackchannelAuthenticationInteractionService backchannelAuthenticationInteractionService, Serilog.ILogger logger)
    {
        _backchannelAuthenticationInteraction = backchannelAuthenticationInteractionService;
        _logger = logger;
    }

    public async Task<IActionResult> OnGetAsync(string id, CancellationToken ct)
    {
        _logger.Here().MethodEntered();
        try
        {
            var result = await _backchannelAuthenticationInteraction.GetLoginRequestByInternalIdAsync(id, ct);
            if (result == null)
            {
                _logger.Here().InvalidBackchannelLoginId(id);
                return RedirectToPage("/Home/Error/Index");
            }

            LoginRequest = result;
            return Page();
        }
        finally
        {
            _logger.Here().MethodExited();
        }
    }
}
