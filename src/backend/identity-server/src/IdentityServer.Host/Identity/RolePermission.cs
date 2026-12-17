namespace IdentityServer.Host.Identity;

public sealed class RolePermission
{
    public string RoleId { get; set; } = string.Empty;

    public string PermissionId { get; set; } = string.Empty;

    public AdminRole Role { get; set; } = null!;

    public Permission Permission { get; set; } = null!;
}
