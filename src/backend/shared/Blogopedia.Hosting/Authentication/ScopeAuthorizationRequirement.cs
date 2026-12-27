using Microsoft.AspNetCore.Authorization;

namespace Blogopedia.Hosting;

public sealed class ScopeAuthorizationRequirement(string scope) : IAuthorizationRequirement
{
    public string Scope { get; } = scope;
}
