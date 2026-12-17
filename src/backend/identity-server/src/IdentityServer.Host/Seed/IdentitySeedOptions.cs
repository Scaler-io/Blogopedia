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
}

public sealed class SeedAccount
{
    public string Email { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
