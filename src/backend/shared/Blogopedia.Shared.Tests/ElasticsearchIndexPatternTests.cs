using Blogopedia.Observability;
using Microsoft.Extensions.Configuration;

namespace Blogopedia.Shared.Tests;

public sealed class ElasticsearchIndexPatternTests
{
    [Theory]
    [InlineData("Blogopedia.ContentService.Api-{environment}", "Development", "blogopedia.contentservice.api-development")]
    [InlineData("Blogopedia.Gateway-{environment}", "Production", "blogopedia.gateway-production")]
    [InlineData("Blogopedia.IdentityServer-{environment}", "Development", "blogopedia.identityserver-development")]
    public void ResolveIndexName_AppliesEnvironmentAndLowercases(string pattern, string environment, string expected)
    {
        var resolved = ElasticsearchLogConfiguration.ResolveIndexName(pattern, environment);

        Assert.Equal(expected, resolved);
    }

    [Fact]
    public void ContentApi_UsesItsOwnIndexPattern()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("content-appsettings.json")
            .Build();

        var options = configuration.GetSection(ObservabilityOptions.SectionName).Get<ObservabilityOptions>();

        Assert.NotNull(options);
        Assert.Equal("Blogopedia.ContentService.Api-{environment}", options.Elasticsearch.IndexPattern);
        Assert.True(options.Elasticsearch.AutoRegisterTemplate);
    }
}
