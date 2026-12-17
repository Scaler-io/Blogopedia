using Blogopedia.Contracts.Constants;

namespace Blogopedia.Shared.Tests;

public sealed class ApiVersionTests
{
    [Theory]
    [InlineData("v1", "v1")]
    [InlineData("1", "v1")]
    [InlineData("V2", "v2")]
    [InlineData(null, "v1")]
    public void Normalize_UsesBlogopediaVersionPrefix(string? version, string expected)
    {
        Assert.Equal(expected, ApiVersions.Normalize(version));
    }

    [Theory]
    [InlineData("api/v1/content/posts", "v1", true)]
    [InlineData("api/v2/content/posts", "v1", false)]
    [InlineData("/api/v2/content/posts", "2", true)]
    [InlineData("health", "v1", false)]
    public void MatchesPath_UsesApiVersionPrefix(string path, string version, bool expected)
    {
        Assert.Equal(expected, ApiVersions.MatchesPath(path, version));
    }

    [Fact]
    public void ApiRoutes_KeepVersionedServicePrefix()
    {
        Assert.Equal("api/v1/content", ApiRoutes.For("content"));
        Assert.Equal("api/v2/content", ApiRoutes.For("content", "v2"));
    }
}
