namespace IdentityServer.Host.Seed;

public sealed class IdentitySeedOptions
{
    public const string SectionName = "IdentitySeed";

    public SeedAccount Admin { get; set; } = new()
    {
        Email = "admin@blogopedia.dev",
        UserName = "admin",
        DisplayName = "Blogopedia Admin",
        Password = "Blogopedia-Admin-1!"
    };

    public SeedAccount ContentManager { get; set; } = new()
    {
        Email = "manager@blogopedia.dev",
        UserName = "manager",
        DisplayName = "Blogopedia Content Manager",
        Password = "Blogopedia-Manager-1!"
    };

    public SeedAccount IdentityAdmin { get; set; } = new()
    {
        Email = "identity-admin@blogopedia.dev",
        UserName = "identity-admin",
        DisplayName = "Blogopedia Identity Admin",
        Password = "Blogopedia-Identity-1!"
    };

    public SeedAccount GatewayAdmin { get; set; } = new()
    {
        Email = "gateway-admin@blogopedia.dev",
        UserName = "gateway-admin",
        DisplayName = "Blogopedia Gateway Admin",
        Password = "Blogopedia-Gateway-1!"
    };
}

public sealed class SeedAccount
{
    public string Email { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
