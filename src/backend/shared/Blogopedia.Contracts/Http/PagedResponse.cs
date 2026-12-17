namespace Blogopedia.Contracts.Http;

public sealed class PagedResponse<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];

    public int Page { get; set; } = PagingQuery.DefaultPage;

    public int PageSize { get; set; } = PagingQuery.DefaultPageSize;

    public int TotalCount { get; set; }
}
