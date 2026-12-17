namespace Blogopedia.Contracts.Http;

public sealed class PagingQuery
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    public int Page { get; set; } = DefaultPage;

    public int PageSize { get; set; } = DefaultPageSize;

    public string? Sort { get; set; }

    public PagingQuery Normalize()
    {
        Page = Page < 1 ? DefaultPage : Page;
        PageSize = PageSize < 1 ? DefaultPageSize : Math.Min(PageSize, MaxPageSize);
        return this;
    }
}
