using Microsoft.AspNetCore.Identity;

namespace IdentityServer.Host.Identity;

public sealed class AdminRole : IdentityRole
{
    public string Description { get; set; } = string.Empty;

    public bool IsSystemRole { get; set; } = true;
}
