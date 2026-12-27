using System.Security.Claims;
using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.Http;

namespace Blogopedia.Hosting;

public sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    public string? Subject => User?.FindFirst(ClaimNames.Subject)?.Value;

    public string? Tenant => User?.FindFirst(ClaimNames.Tenant)?.Value;

    public string? ClientId => User?.FindFirst(ClaimNames.ClientId)?.Value;

    public IReadOnlyList<string> Roles => Values(ClaimNames.Role);

    public IReadOnlyList<string> Permissions => Values(ClaimNames.Permission);

    public bool HasPermission(string permission) =>
        Permissions.Contains(permission, StringComparer.Ordinal);

    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    private IReadOnlyList<string> Values(string claimType) =>
        User?.FindAll(claimType).Select(claim => claim.Value).ToArray() ?? [];
}
