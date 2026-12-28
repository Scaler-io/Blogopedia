using Blogopedia.Contracts.Http;

namespace MediaService.Application.Models.Media;

public sealed class MediaListQuery
{
    public string? OwnerId { get; set; }

    public string? Status { get; set; }

    public PagingQuery Paging { get; set; } = new();
}
