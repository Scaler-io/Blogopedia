using Blogopedia.Contracts.Http;
using MediaService.Application.Abstractions.Media;
using MediaService.Application.Models.Media;
using MediaService.Domain.Entities.Media;
using MediaService.Domain.Enums.Media;
using Microsoft.EntityFrameworkCore;

namespace MediaService.Infrastructure.Persistence.Repositories.Media;

public sealed class MediaAssetRepository(MediaDbContext dbContext) : IMediaAssetRepository
{
    public Task<MediaAsset?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.MediaAssets.FirstOrDefaultAsync(asset => asset.Id == id, cancellationToken);

    public async Task AddAsync(MediaAsset asset, CancellationToken cancellationToken)
    {
        dbContext.MediaAssets.Add(asset);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(MediaAsset asset, CancellationToken cancellationToken)
    {
        dbContext.MediaAssets.Update(asset);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(MediaAsset asset, CancellationToken cancellationToken)
    {
        dbContext.MediaAssets.Remove(asset);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResponse<MediaAsset>> ListAsync(MediaListQuery query, CancellationToken cancellationToken)
    {
        var paging = query.Paging.Normalize();
        var source = dbContext.MediaAssets.AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.OwnerId))
        {
            source = source.Where(asset => asset.OwnerId == query.OwnerId);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            source = source.Where(asset => asset.Status == query.Status);
        }

        var total = await source.CountAsync(cancellationToken);
        var items = await source
            .OrderByDescending(asset => asset.CreatedAt)
            .Skip((paging.Page - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<MediaAsset>
        {
            Items = items,
            Page = paging.Page,
            PageSize = paging.PageSize,
            TotalCount = total
        };
    }

    public async Task<IReadOnlyList<MediaAsset>> ListExpiredPendingAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        await dbContext.MediaAssets
            .Where(asset => asset.Status == MediaStatus.PendingUpload && asset.UploadExpiresAt < now)
            .ToListAsync(cancellationToken);
}
