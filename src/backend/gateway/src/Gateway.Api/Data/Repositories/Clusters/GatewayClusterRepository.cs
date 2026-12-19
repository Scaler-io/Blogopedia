using Blogopedia.Contracts.Http;
using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Gateway.Api.Data.Repositories.Clusters;

public sealed class GatewayClusterRepository(GatewayDbContext dbContext) : IGatewayClusterRepository
{
    public Task<GatewayCluster?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        WithDetails().FirstOrDefaultAsync(cluster => cluster.Id == id, cancellationToken);

    public Task<GatewayCluster?> GetByClusterIdAsync(string clusterId, CancellationToken cancellationToken) =>
        WithDetails().FirstOrDefaultAsync(cluster => cluster.ClusterId == clusterId, cancellationToken);

    public Task<bool> ClusterIdExistsAsync(string clusterId, Guid? excludeId, CancellationToken cancellationToken) =>
        dbContext.Clusters.AnyAsync(cluster => cluster.ClusterId == clusterId && cluster.Id != excludeId, cancellationToken);

    public async Task<PagedResponse<GatewayCluster>> ListAsync(string? search, PagingQuery paging, CancellationToken cancellationToken)
    {
        var query = dbContext.Clusters.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(cluster => EF.Functions.ILike(cluster.ClusterId, pattern));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(cluster => cluster.ClusterId)
            .Skip((paging.Page - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .Include(cluster => cluster.Destinations)
            .Include(cluster => cluster.Routes)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return new PagedResponse<GatewayCluster>
        {
            Items = items,
            Page = paging.Page,
            PageSize = paging.PageSize,
            TotalCount = total
        };
    }

    public Task<int> CountAsync(CancellationToken cancellationToken) => dbContext.Clusters.CountAsync(cancellationToken);

    public async Task AddAsync(GatewayCluster cluster, CancellationToken cancellationToken)
    {
        dbContext.Clusters.Add(cluster);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SaveAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);

    public async Task DeleteAsync(GatewayCluster cluster, CancellationToken cancellationToken)
    {
        dbContext.Clusters.Remove(cluster);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<GatewayCluster> WithDetails() =>
        dbContext.Clusters
            .Include(cluster => cluster.Destinations)
            .Include(cluster => cluster.Routes)
            .AsSplitQuery();
}
