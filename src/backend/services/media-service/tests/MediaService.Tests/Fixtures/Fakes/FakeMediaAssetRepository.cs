using Blogopedia.Contracts.Http;
using MediaService.Application.Abstractions.Media;
using MediaService.Application.Models.Media;
using MediaService.Domain.Entities.Media;
using MediaService.Domain.Enums.Media;

namespace MediaService.Tests.Fixtures.Fakes;

public sealed class FakeMediaAssetRepository : IMediaAssetRepository
{
    private readonly Dictionary<Guid, MediaAsset> _assets = [];

    public IReadOnlyCollection<MediaAsset> Assets => _assets.Values;

    public Task<MediaAsset?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_assets.TryGetValue(id, out var asset) ? Clone(asset) : null);

    public Task AddAsync(MediaAsset asset, CancellationToken cancellationToken)
    {
        _assets[asset.Id] = Clone(asset);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(MediaAsset asset, CancellationToken cancellationToken)
    {
        _assets[asset.Id] = Clone(asset);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(MediaAsset asset, CancellationToken cancellationToken)
    {
        _assets.Remove(asset.Id);
        return Task.CompletedTask;
    }

    public Task<PagedResponse<MediaAsset>> ListAsync(MediaListQuery query, CancellationToken cancellationToken)
    {
        var paging = query.Paging.Normalize();
        var items = _assets.Values
            .Where(asset => string.IsNullOrWhiteSpace(query.OwnerId) || asset.OwnerId == query.OwnerId)
            .Where(asset => string.IsNullOrWhiteSpace(query.Status) || asset.Status == query.Status)
            .OrderByDescending(asset => asset.CreatedAt)
            .ToArray();
        return Task.FromResult(new PagedResponse<MediaAsset>
        {
            Items = items.Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize).Select(Clone).ToArray(),
            Page = paging.Page,
            PageSize = paging.PageSize,
            TotalCount = items.Length
        });
    }

    public Task<IReadOnlyList<MediaAsset>> ListExpiredPendingAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<MediaAsset>>(
            _assets.Values
                .Where(asset => asset.Status == MediaStatus.PendingUpload && asset.UploadExpiresAt < now)
                .Select(Clone)
                .ToArray());

    public void Seed(MediaAsset asset) => _assets[asset.Id] = Clone(asset);

    private static MediaAsset Clone(MediaAsset asset) => new()
    {
        Id = asset.Id,
        OwnerId = asset.OwnerId,
        OwnerTenant = asset.OwnerTenant,
        Kind = asset.Kind,
        FileName = asset.FileName,
        ContentType = asset.ContentType,
        SizeBytes = asset.SizeBytes,
        Status = asset.Status,
        OriginalBlobName = asset.OriginalBlobName,
        ThumbnailBlobName = asset.ThumbnailBlobName,
        CoverBlobName = asset.CoverBlobName,
        AvatarBlobName = asset.AvatarBlobName,
        Width = asset.Width,
        Height = asset.Height,
        CreatedAt = asset.CreatedAt,
        ProcessedAt = asset.ProcessedAt,
        UploadExpiresAt = asset.UploadExpiresAt,
        FailureReason = asset.FailureReason
    };
}
