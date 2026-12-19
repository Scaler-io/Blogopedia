using Blogopedia.Contracts.Constants;

namespace Gateway.Api.Configuration;

public sealed class GatewayAuthenticationOptions
{
    public const string SectionName = "Gateway:Authentication";

    public string Authority { get; set; } = "http://localhost:5100";

    public string Audience { get; set; } = Audiences.BlogopediaApi;

    public bool RequireHttpsMetadata { get; set; }

    public string[] ValidIssuers { get; set; } = [];
}
