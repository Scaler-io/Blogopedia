using Microsoft.AspNetCore.Authorization;

namespace IdentityServer.Host.Configuration;

public sealed class AdminPermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}
