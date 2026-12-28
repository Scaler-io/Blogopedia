using AutoMapper;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using MediaService.Api.Contracts.V1.Media;
using MediaService.Application.Abstractions.Media;
using MediaService.Application.Models.Media;
using MediaService.Domain.Constants.Media;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaService.Api.Controllers.V1.Internal;

[ApiController]
[Route("internal/v1/media")]
[Authorize(Policy = "scope:" + Scopes.MediaInternal)]
public sealed class InternalMediaController(IMediaCatalogService media, IMapper mapper) : ControllerBase
{
    [HttpGet("{mediaId:guid}")]
    [ProducesResponseType(typeof(MediaAssetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid mediaId, CancellationToken cancellationToken)
    {
        var result = await media.GetInternalAsync(mediaId, cancellationToken);
        return this.OkOrFailure(result.Map(mapper.Map<MediaAssetResponse>));
    }

    [HttpGet("{mediaId:guid}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFile(Guid mediaId, CancellationToken cancellationToken)
    {
        var result = await media.GetInternalFileAsync(mediaId, cancellationToken);
        return result.IsSuccess
            ? File(result.Value.Content, result.Value.ContentType)
            : this.Failure(result.Error);
    }

    [HttpPut("{mediaId:guid}/derivatives")]
    [Authorize(Policy = "scope:" + Scopes.MediaInternal + "|client:" + Clients.MediaProcessor)]
    [ProducesResponseType(typeof(MediaAssetResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> StoreDerivatives(
        Guid mediaId,
        IFormFile? thumbnail,
        IFormFile? cover,
        IFormFile? avatar,
        CancellationToken cancellationToken)
    {
        await using var thumbnailStream = thumbnail?.OpenReadStream();
        await using var coverStream = cover?.OpenReadStream();
        await using var avatarStream = avatar?.OpenReadStream();
        var upload = new DerivativeUpload
        {
            Thumbnail = thumbnailStream,
            Cover = coverStream,
            Avatar = avatarStream,
            ContentType = thumbnail?.ContentType ?? cover?.ContentType ?? avatar?.ContentType ?? MediaContentTypes.Jpeg
        };
        var result = await media.StoreDerivativesAsync(mediaId, upload, cancellationToken);
        return this.OkOrFailure(result.Map(mapper.Map<MediaAssetResponse>));
    }

    [HttpPost("avatars/uploads")]
    [Authorize(Policy = "scope:" + Scopes.MediaInternal + "|client:" + Clients.IdentityServer)]
    [ProducesResponseType(typeof(StartUploadResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> StartAvatar(StartAvatarUploadRequest request, CancellationToken cancellationToken)
    {
        var input = mapper.Map<StartUploadInput>(request);
        var result = await media.StartUploadAsync(
            input,
            MediaAccessContext.InternalOwner(request.OwnerId, request.OwnerTenant),
            cancellationToken);
        return this.OkOrFailure(result.Map(mapper.Map<StartUploadResponse>));
    }

    [HttpPost("avatars/{mediaId:guid}/complete")]
    [Authorize(Policy = "scope:" + Scopes.MediaInternal + "|client:" + Clients.IdentityServer)]
    [ProducesResponseType(typeof(MediaAssetResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> CompleteAvatar(Guid mediaId, CancellationToken cancellationToken)
    {
        var result = await media.CompleteAvatarUploadAsync(mediaId, cancellationToken);
        return this.OkOrFailure(result.Map(mapper.Map<MediaAssetResponse>));
    }

    [HttpPatch("{mediaId:guid}/processing")]
    [Authorize(Policy = "scope:" + Scopes.MediaInternal + "|client:" + Clients.MediaProcessor)]
    [ProducesResponseType(typeof(MediaAssetResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateProcessing(
        Guid mediaId,
        ProcessingUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await media.UpdateProcessingAsync(mediaId, mapper.Map<ProcessingUpdateInput>(request), cancellationToken);
        return this.OkOrFailure(result.Map(mapper.Map<MediaAssetResponse>));
    }
}
