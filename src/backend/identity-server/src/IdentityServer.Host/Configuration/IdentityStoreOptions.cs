namespace IdentityServer.Host.Configuration;

public sealed class IdentityStoreOptions
{
    public const string SectionName = "IdentityStores";

    public string IdsConfig { get; set; } = string.Empty;

    public string IdsOperational { get; set; } = string.Empty;

    public string AdminUsers { get; set; } = string.Empty;

    public string UserUsers { get; set; } = string.Empty;
}
