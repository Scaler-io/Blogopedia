using Blogopedia.Contracts.Http;
using MediaService.Application.Models.Media;

namespace MediaService.Application.Abstractions.Media;

public interface IMediaCatalogService
{
    Task<Result<StartUploadResult>> StartUploadAsync(StartUploadInput input, MediaAccessContext access, CancellationToken cancellationToken);

    Task<Result<MediaAssetModel>> CompleteUploadAsync(Guid mediaId, MediaAccessContext access, CancellationToken cancellationToken);

    Task<Result<MediaAssetModel>> CompleteAvatarUploadAsync(Guid mediaId, CancellationToken cancellationToken);

    Task<Result<MediaAssetModel>> GetAsync(Guid mediaId, MediaAccessContext access, CancellationToken cancellationToken);

    Task<Result<MediaFileResult>> GetFileAsync(Guid mediaId, MediaAccessContext access, bool thumbnail, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid mediaId, MediaAccessContext access, CancellationToken cancellationToken);

    Task<Result<PagedResponse<MediaAssetModel>>> ListAdminAsync(MediaListQuery query, CancellationToken cancellationToken);

    Task<Result<MediaAssetModel>> GetInternalAsync(Guid mediaId, CancellationToken cancellationToken);

    Task<Result<MediaBlobContent>> GetInternalFileAsync(Guid mediaId, CancellationToken cancellationToken);

    Task<Result<MediaAssetModel>> StoreDerivativesAsync(Guid mediaId, DerivativeUpload upload, CancellationToken cancellationToken);

    Task<Result<MediaAssetModel>> UpdateProcessingAsync(Guid mediaId, ProcessingUpdateInput input, CancellationToken cancellationToken);

    Task SweepExpiredUploadsAsync(CancellationToken cancellationToken);
}
