using Blogopedia.Contracts.Constants;
using Blogopedia.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Blogopedia.Shared.Tests.Fixtures;

[ApiController]
public sealed class DomainApiAuthController(ICurrentUser currentUser) : ControllerBase
{
    [Authorize]
    [HttpGet("/api/v1/kit/me")]
    public IActionResult Me() => Ok(new { currentUser.Subject, currentUser.Tenant });

    [Authorize]
    [HttpGet("/internal/v1/kit/open")]
    public IActionResult Open() => Ok(new { currentUser.ClientId });

    [HttpGet("/internal/v1/kit/anon")]
    public IActionResult AnonymousInternal() => Ok(new { currentUser.ClientId });

    [Authorize(Policy = DomainApiPolicies.Machine)]
    [HttpGet("/internal/v1/kit/ping")]
    public IActionResult Ping() => Ok(new { currentUser.ClientId });

    [Authorize(Policy = "scope:media.internal|client:svc-identity-server")]
    [HttpPost("/internal/v1/media/avatars")]
    public IActionResult Avatar() => Ok(new { currentUser.ClientId, scope = Scopes.MediaInternal });
}
