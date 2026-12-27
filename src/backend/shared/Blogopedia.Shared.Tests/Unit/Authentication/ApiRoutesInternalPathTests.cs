using Blogopedia.Contracts.Constants;

namespace Blogopedia.Shared.Tests.Unit.Authentication;

[Trait("Category", "Unit")]
public sealed class ApiRoutesInternalPathTests
{
    [Theory]
    [InlineData("/internal/v1/content/posts/1/publication", true)]
    [InlineData("/internal", true)]
    [InlineData("/api/v1/content/posts", false)]
    [InlineData("/health", false)]
    public void IsInternalPath_DetectsInternalRoutes(string path, bool expected) =>
        Assert.Equal(expected, ApiRoutes.IsInternalPath(path));
}
