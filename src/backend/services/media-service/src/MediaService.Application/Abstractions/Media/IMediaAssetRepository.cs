using Blogopedia.Contracts.Http;
using MediaService.Application.Models.Media;
using MediaService.Domain.Entities.Media;

namespace MediaService.Application.Abstractions.Media;

public interface IMediaAssetRepository
{
    Task<MediaAsset?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(MediaAsset asset, CancellationToken cancellationToken);

    Task UpdateAsync(MediaAsset asset, CancellationToken cancellationToken);

    Task DeleteAsync(MediaAsset asset, CancellationToken cancellationToken);

    Task<PagedResponse<MediaAsset>> ListAsync(MediaListQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<MediaAsset>> ListExpiredPendingAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
