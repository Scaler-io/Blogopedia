using Blogopedia.Contracts.Http;

namespace Blogopedia.Shared.Tests;

public sealed class PagingQueryTests
{
    [Fact]
    public void Normalize_UsesDefaultsAndCapsPageSize()
    {
        var query = new PagingQuery
        {
            Page = 0,
            PageSize = 500
        }.Normalize();

        Assert.Equal(PagingQuery.DefaultPage, query.Page);
        Assert.Equal(PagingQuery.MaxPageSize, query.PageSize);
    }

    [Fact]
    public void PagedResponse_UsesPlanDefaults()
    {
        var response = new PagedResponse<string>();

        Assert.Empty(response.Items);
        Assert.Equal(1, response.Page);
        Assert.Equal(20, response.PageSize);
        Assert.Equal(0, response.TotalCount);
    }
}
