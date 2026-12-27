namespace Blogopedia.Hosting;

public sealed class BlogopediaClientCredentialsOptions
{
    public const string SectionName = "Blogopedia:ClientCredentials";

    public string Authority { get; set; } = "http://localhost:5100";

    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty;

    public int RefreshSkewSeconds { get; set; } = 60;
}
