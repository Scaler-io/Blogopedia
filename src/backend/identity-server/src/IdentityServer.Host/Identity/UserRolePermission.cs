namespace IdentityServer.Host.Identity;

public sealed class UserRolePermission
{
    public string RoleId { get; set; } = string.Empty;

    public string PermissionId { get; set; } = string.Empty;

    public UserRole Role { get; set; } = null!;

    public Permission Permission { get; set; } = null!;
}
