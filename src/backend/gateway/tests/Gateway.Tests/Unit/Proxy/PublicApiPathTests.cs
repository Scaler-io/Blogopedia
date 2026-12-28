using Gateway.Api.Services.Proxy;
using Microsoft.AspNetCore.Http;

namespace Gateway.Tests.Unit.Proxy;

[Trait("Category", "Unit")]
public sealed class PublicApiPathTests
{
    [Theory]
    [InlineData("/media/uploads", true)]
    [InlineData("/media", true)]
    [InlineData("/api/v1/media/uploads", false)]
    [InlineData("/api/v1/gateway/apis", false)]
    [InlineData("/internal/v1/media/uploads", false)]
    [InlineData("/health", false)]
    public void VersionlessPublicPathsRequireTheApiVersionHeader(string path, bool required) =>
        Assert.Equal(required, PublicApiPath.RequiresApiVersion(new PathString(path)));

    [Theory]
    [InlineData("v1", "v1")]
    [InlineData("V1", "v1")]
    [InlineData("1", "v1")]
    public void ReadsANormalizedApiVersion(string header, string expected)
    {
        Assert.True(PublicApiPath.TryReadVersion(header, out var version));
        Assert.Equal(expected, version);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("v1.0")]
    [InlineData("latest")]
    public void RejectsAMissingOrInvalidApiVersion(string? header) =>
        Assert.False(PublicApiPath.TryReadVersion(header, out _));

    [Fact]
    public void RewritesThePublicPathWithTheHeaderVersion()
    {
        var destination = PublicApiPath.ToDestinationPath(new PathString("/media/uploads"), "v1");
        Assert.Equal("/api/v1/media/uploads", destination.Value);
    }
}
