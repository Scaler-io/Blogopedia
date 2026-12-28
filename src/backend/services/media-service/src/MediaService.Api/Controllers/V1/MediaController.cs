using Asp.Versioning;
using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using MediaService.Api.Contracts.V1.Media;
using MediaService.Api.Factories;
using MediaService.Api.OpenApi.Examples.V1.Media;
using MediaService.Application.Abstractions.Media;
using MediaService.Application.Models.Media;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaService.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/media")]
public sealed class MediaController(
    IMediaCatalogService media,
    ICurrentUser currentUser,
    IMapper mapper) : ControllerBase
{
    [HttpPost("uploads")]
    [Authorize]
    [OpenApiRequestExample(typeof(StartUploadRequestExample))]
    [OpenApiResponseExample(StatusCodes.Status201Created, typeof(StartUploadResponseExample))]
    [ProducesResponseType(typeof(StartUploadResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Start(StartUploadRequest request, CancellationToken cancellationToken)
    {
        var input = mapper.Map<StartUploadInput>(request);
        input.OwnerId = currentUser.Subject ?? string.Empty;
        input.OwnerTenant = currentUser.Tenant ?? string.Empty;
        var result = await media.StartUploadAsync(input, MediaAccessFactory.From(currentUser), cancellationToken);
        return this.CreatedOrFailure(
            result.Map(mapper.Map<StartUploadResponse>),
            nameof(Get),
            response => new { version = "1", mediaId = response.MediaId });
    }

    [HttpPost("{mediaId:guid}/complete")]
    [Authorize]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(MediaAssetResponseExample))]
    [ProducesResponseType(typeof(MediaAssetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Complete(Guid mediaId, CancellationToken cancellationToken)
    {
        var result = await media.CompleteUploadAsync(mediaId, MediaAccessFactory.From(currentUser), cancellationToken);
        return this.OkOrFailure(result.Map(mapper.Map<MediaAssetResponse>));
    }

    [HttpGet("{mediaId:guid}")]
    [AllowAnonymous]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(MediaAssetResponseExample))]
    [ProducesResponseType(typeof(MediaAssetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid mediaId, CancellationToken cancellationToken)
    {
        var result = await media.GetAsync(mediaId, MediaAccessFactory.From(currentUser), cancellationToken);
        return this.OkOrFailure(result.Map(mapper.Map<MediaAssetResponse>));
    }

    [HttpGet("{mediaId:guid}/file")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetFile(Guid mediaId, CancellationToken cancellationToken)
    {
        var result = await media.GetFileAsync(mediaId, MediaAccessFactory.From(currentUser), thumbnail: false, cancellationToken);
        return result.IsSuccess ? Redirect(result.Value.RedirectUrl) : this.Failure(result.Error);
    }

    [HttpGet("{mediaId:guid}/thumbnail")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetThumbnail(Guid mediaId, CancellationToken cancellationToken)
    {
        var result = await media.GetFileAsync(mediaId, MediaAccessFactory.From(currentUser), thumbnail: true, cancellationToken);
        return result.IsSuccess ? Redirect(result.Value.RedirectUrl) : this.Failure(result.Error);
    }

    [HttpDelete("{mediaId:guid}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid mediaId, CancellationToken cancellationToken)
    {
        var result = await media.DeleteAsync(mediaId, MediaAccessFactory.From(currentUser), cancellationToken);
        return this.NoContentOrFailure(result);
    }
}
