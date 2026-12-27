using Blogopedia.Contracts.Constants;

namespace Blogopedia.Hosting;

public sealed class BlogopediaAuthenticationOptions
{
    public const string SectionName = "Blogopedia:Authentication";

    public string Authority { get; set; } = "http://localhost:5100";

    public string Audience { get; set; } = Audiences.BlogopediaApi;

    public string InternalAudience { get; set; } = Audiences.BlogopediaInternal;

    public bool RequireHttpsMetadata { get; set; }

    public string[] ValidIssuers { get; set; } = [];
}
