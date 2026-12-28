using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Observability;
using FluentValidation;
using MediaService.Application.Abstractions.Media;
using MediaService.Application.Errors.Media;
using MediaService.Application.Factories.Media;
using MediaService.Application.Models.Media;
using MediaService.Application.Options;
using MediaService.Application.Policies.Media;
using MediaService.Domain.Constants.Media;
using MediaService.Domain.Entities.Media;
using MediaService.Domain.Enums.Media;
using MediaService.Domain.Rules.Media;
using Microsoft.Extensions.Options;
using Serilog;

namespace MediaService.Application.Services.Media;

public sealed class MediaCatalogService(
    IMediaAssetRepository repository,
    IMediaBlobStore blobStore,
    IMediaEventPublisher events,
    IValidator<StartUploadInput> startValidator,
    IValidator<ProcessingUpdateInput> processingValidator,
    IOptions<MediaStorageOptions> storageOptions,
    IOptions<MediaLimitOptions> limitOptions,
    IMapper mapper,
    ILogger logger) : IMediaCatalogService
{
    public async Task<Result<StartUploadResult>> StartUploadAsync(
        StartUploadInput input,
        MediaAccessContext access,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await startValidator.ValidateAndThrowAsync(input, cancellationToken);
            var permission = MediaAccessPolicy.CheckUpload(input.Kind, access);
            if (permission is not null)
            {
                return Result<StartUploadResult>.Failure(permission);
            }

            if (!MediaRules.IsAllowedType(input.Kind, input.ContentType))
            {
                return Result<StartUploadResult>.Failure(MediaErrors.TypeNotAllowed());
            }

            if (!limitOptions.Value.Allows(input.Kind, input.SizeBytes))
            {
                return Result<StartUploadResult>.Failure(MediaErrors.SizeExceeded());
            }

            var now = DateTimeOffset.UtcNow;
            var expiresAt = now.AddMinutes(storageOptions.Value.UploadSasMinutes);
            var asset = MediaAsset.StartUpload(
                input.OwnerId,
                input.OwnerTenant,
                input.Kind,
                input.FileName,
                input.ContentType,
                input.SizeBytes,
                now,
                expiresAt);

            await repository.AddAsync(asset, cancellationToken);
            var uploadUrl = await blobStore.CreateWriteSasAsync(
                asset.OriginalBlobName,
                asset.ContentType,
                expiresAt,
                cancellationToken);

            logger.Here().Information("Started media upload {MediaId} for owner {OwnerId}", asset.Id, asset.OwnerId);
            return Result<StartUploadResult>.Success(new StartUploadResult
            {
                MediaId = asset.Id.ToString("D"),
                UploadUrl = uploadUrl.ToString(),
                RequiredHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["x-ms-blob-type"] = "BlockBlob",
                    ["Content-Type"] = asset.ContentType
                },
                ExpiresAt = expiresAt
            });
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<MediaAssetModel>> CompleteUploadAsync(
        Guid mediaId,
        MediaAccessContext access,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var asset = await repository.GetByIdAsync(mediaId, cancellationToken);
            if (asset is null)
            {
                return NotFound(mediaId);
            }

            if (!MediaAccessPolicy.CanMutate(asset, access))
            {
                return Result<MediaAssetModel>.Failure(MediaErrors.Forbidden());
            }

            if (!asset.CanComplete)
            {
                return Result<MediaAssetModel>.Failure(MediaErrors.AlreadyCompleted());
            }

            if (asset.IsUploadExpired(DateTimeOffset.UtcNow))
            {
                return Result<MediaAssetModel>.Failure(MediaErrors.UploadExpired());
            }

            var properties = await blobStore.GetPropertiesAsync(asset.OriginalBlobName, cancellationToken);
            if (properties is null)
            {
                return Result<MediaAssetModel>.Failure(MediaErrors.BlobMissing());
            }

            if (!limitOptions.Value.Allows(asset.Kind, properties.SizeBytes))
            {
                await FailAndDeleteBlobAsync(asset, "Stored blob exceeds the allowed size.", cancellationToken);
                return Result<MediaAssetModel>.Failure(MediaErrors.SizeExceeded());
            }

            var prefix = await blobStore.ReadPrefixAsync(asset.OriginalBlobName, MediaRules.SniffLength, cancellationToken);
            var sniffed = ContentSniffer.Detect(prefix);
            if (sniffed is null || !MediaRules.IsAllowedType(asset.Kind, sniffed))
            {
                await FailAndDeleteBlobAsync(asset, "Stored blob type is not allowed.", cancellationToken);
                return Result<MediaAssetModel>.Failure(MediaErrors.TypeNotAllowed());
            }

            asset.CompleteUpload(sniffed, properties.SizeBytes, DateTimeOffset.UtcNow);
            await repository.UpdateAsync(asset, cancellationToken);
            await events.PublishUploadedAsync(MediaEventFactory.Uploaded(asset), cancellationToken);

            var model = mapper.Map<MediaAssetModel>(asset);
            if (asset.IsReady)
            {
                await events.PublishProcessedAsync(MediaEventFactory.Processed(model), cancellationToken);
            }

            logger.Here().Information("Completed media upload {MediaId} with status {Status}", asset.Id, asset.Status);
            return Result<MediaAssetModel>.Success(model);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<MediaAssetModel>> CompleteAvatarUploadAsync(
        Guid mediaId,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var asset = await repository.GetByIdAsync(mediaId, cancellationToken);
            if (asset is null || asset.Kind != MediaKind.Avatar)
            {
                return NotFound(mediaId);
            }

            return await CompleteUploadAsync(
                mediaId,
                MediaAccessContext.InternalOwner(asset.OwnerId, asset.OwnerTenant),
                cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<MediaAssetModel>> GetAsync(
        Guid mediaId,
        MediaAccessContext access,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var asset = await repository.GetByIdAsync(mediaId, cancellationToken);
            if (asset is null)
            {
                return NotFound(mediaId);
            }

            if (!MediaAccessPolicy.CanReadMetadata(asset, access))
            {
                return Result<MediaAssetModel>.Failure(MediaErrors.Forbidden());
            }

            return Success(asset);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<MediaFileResult>> GetFileAsync(
        Guid mediaId,
        MediaAccessContext access,
        bool thumbnail,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var asset = await repository.GetByIdAsync(mediaId, cancellationToken);
            if (asset is null)
            {
                return Result<MediaFileResult>.Failure(MediaErrors.NotFound(mediaId.ToString("D")));
            }

            if (!asset.IsReady)
            {
                return Result<MediaFileResult>.Failure(MediaErrors.NotReady());
            }

            var accessError = MediaAccessPolicy.CheckFile(asset, access, thumbnail);
            if (accessError is not null)
            {
                return Result<MediaFileResult>.Failure(accessError);
            }

            var expiresAt = DateTimeOffset.UtcNow.AddMinutes(storageOptions.Value.ReadSasMinutes);
            var readUrl = await blobStore.CreateReadSasAsync(asset.ReadableBlobName(thumbnail), expiresAt, cancellationToken);
            return Result<MediaFileResult>.Success(new MediaFileResult { RedirectUrl = readUrl.ToString() });
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result> DeleteAsync(Guid mediaId, MediaAccessContext access, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var asset = await repository.GetByIdAsync(mediaId, cancellationToken);
            if (asset is null)
            {
                return Result.Failure(MediaErrors.NotFound(mediaId.ToString("D")));
            }

            if (!MediaAccessPolicy.CanMutate(asset, access))
            {
                return Result.Failure(MediaErrors.Forbidden());
            }

            foreach (var blobName in asset.BlobNames())
            {
                await blobStore.DeleteAsync(blobName, cancellationToken);
            }

            await repository.DeleteAsync(asset, cancellationToken);
            await events.PublishDeletedAsync(MediaEventFactory.Deleted(asset), cancellationToken);
            logger.Here().Information("Deleted media {MediaId}", asset.Id);
            return Result.Success();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<PagedResponse<MediaAssetModel>>> ListAdminAsync(
        MediaListQuery query,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var page = await repository.ListAsync(query, cancellationToken);
            return Result<PagedResponse<MediaAssetModel>>.Success(new PagedResponse<MediaAssetModel>
            {
                Items = page.Items.Select(mapper.Map<MediaAssetModel>).ToArray(),
                Page = page.Page,
                PageSize = page.PageSize,
                TotalCount = page.TotalCount
            });
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<MediaAssetModel>> GetInternalAsync(Guid mediaId, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var asset = await repository.GetByIdAsync(mediaId, cancellationToken);
            return asset is null ? NotFound(mediaId) : Success(asset);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<MediaBlobContent>> GetInternalFileAsync(Guid mediaId, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var asset = await repository.GetByIdAsync(mediaId, cancellationToken);
            if (asset is null)
            {
                return Result<MediaBlobContent>.Failure(MediaErrors.NotFound(mediaId.ToString("D")));
            }

            if (!await blobStore.ExistsAsync(asset.OriginalBlobName, cancellationToken))
            {
                return Result<MediaBlobContent>.Failure(MediaErrors.BlobMissing());
            }

            return Result<MediaBlobContent>.Success(await blobStore.OpenReadAsync(asset.OriginalBlobName, cancellationToken));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<MediaAssetModel>> StoreDerivativesAsync(
        Guid mediaId,
        DerivativeUpload upload,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var asset = await repository.GetByIdAsync(mediaId, cancellationToken);
            if (asset is null)
            {
                return NotFound(mediaId);
            }

            asset.ThumbnailBlobName = await StoreDerivativeAsync(
                upload.Thumbnail, MediaBlobNames.Thumbnail(asset.Id), upload.ContentType, cancellationToken)
                ?? asset.ThumbnailBlobName;
            asset.CoverBlobName = await StoreDerivativeAsync(
                upload.Cover, MediaBlobNames.Cover(asset.Id), upload.ContentType, cancellationToken)
                ?? asset.CoverBlobName;
            asset.AvatarBlobName = await StoreDerivativeAsync(
                upload.Avatar, MediaBlobNames.Avatar(asset.Id), upload.ContentType, cancellationToken)
                ?? asset.AvatarBlobName;

            await repository.UpdateAsync(asset, cancellationToken);
            return Success(asset);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<MediaAssetModel>> UpdateProcessingAsync(
        Guid mediaId,
        ProcessingUpdateInput input,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await processingValidator.ValidateAndThrowAsync(input, cancellationToken);
            var asset = await repository.GetByIdAsync(mediaId, cancellationToken);
            if (asset is null)
            {
                return NotFound(mediaId);
            }

            asset.UpdateProcessing(input.Status, input.FailureReason, input.Width, input.Height, DateTimeOffset.UtcNow);
            await repository.UpdateAsync(asset, cancellationToken);
            var model = mapper.Map<MediaAssetModel>(asset);
            if (asset.Status == MediaStatus.Ready)
            {
                await events.PublishProcessedAsync(MediaEventFactory.Processed(model), cancellationToken);
            }
            else if (asset.Status == MediaStatus.Failed)
            {
                await events.PublishProcessingFailedAsync(MediaEventFactory.ProcessingFailed(asset), cancellationToken);
            }

            return Result<MediaAssetModel>.Success(model);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task SweepExpiredUploadsAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var expired = await repository.ListExpiredPendingAsync(DateTimeOffset.UtcNow, cancellationToken);
            foreach (var asset in expired)
            {
                await blobStore.DeleteAsync(asset.OriginalBlobName, cancellationToken);
                await repository.DeleteAsync(asset, cancellationToken);
            }

            if (expired.Count > 0)
            {
                logger.Here().Information("Swept {Count} expired media uploads", expired.Count);
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private static Result<MediaAssetModel> NotFound(Guid mediaId) =>
        Result<MediaAssetModel>.Failure(MediaErrors.NotFound(mediaId.ToString("D")));

    private Result<MediaAssetModel> Success(MediaAsset asset) =>
        Result<MediaAssetModel>.Success(mapper.Map<MediaAssetModel>(asset));

    private async Task<string?> StoreDerivativeAsync(
        Stream? content,
        string blobName,
        string contentType,
        CancellationToken cancellationToken)
    {
        if (content is null)
        {
            return null;
        }

        await blobStore.UploadAsync(blobName, content, contentType, cancellationToken);
        return blobName;
    }

    private async Task FailAndDeleteBlobAsync(MediaAsset asset, string reason, CancellationToken cancellationToken)
    {
        await blobStore.DeleteAsync(asset.OriginalBlobName, cancellationToken);
        asset.Fail(reason, DateTimeOffset.UtcNow);
        await repository.UpdateAsync(asset, cancellationToken);
    }
}
