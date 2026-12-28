using Asp.Versioning;
using AutoMapper;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using MediaService.Api.Contracts.V1.Media;
using MediaService.Application.Abstractions.Media;
using MediaService.Application.Models.Media;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaService.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/media/admin")]
[Authorize(Policy = "tenant:admin|perm:" + Permissions.Admin.MediaManage)]
public sealed class MediaAdminController(IMediaCatalogService media, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<MediaAssetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromQuery] string? ownerId,
        [FromQuery] string? status,
        [FromQuery] PagingQuery paging,
        CancellationToken cancellationToken)
    {
        var result = await media.ListAdminAsync(
            new MediaListQuery { OwnerId = ownerId, Status = status, Paging = paging },
            cancellationToken);
        return this.OkOrFailure(result.Map(page => new PagedResponse<MediaAssetResponse>
        {
            Items = page.Items.Select(mapper.Map<MediaAssetResponse>).ToArray(),
            Page = page.Page,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        }));
    }
}
