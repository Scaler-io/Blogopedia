namespace IdentityServer.Host.Identity;

public sealed class Permission
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public bool IsSystemPermission { get; set; } = true;
}
