using Blogopedia.Contracts.Http;
using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Gateway.Api.Data.Repositories.Apis;

public sealed class GatewayApiRepository(GatewayDbContext dbContext) : IGatewayApiRepository
{
    public Task<GatewayApi?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Apis.FirstOrDefaultAsync(api => api.Id == id, cancellationToken);

    public Task<GatewayApi?> GetDetailsAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Apis
            .Include(api => api.Routes.OrderBy(route => route.Order).ThenBy(route => route.RouteId))
                .ThenInclude(route => route.Cluster)
                    .ThenInclude(cluster => cluster!.Destinations)
            .Include(api => api.Clusters)
                .ThenInclude(cluster => cluster.Destinations)
            .Include(api => api.Clusters)
                .ThenInclude(cluster => cluster.Routes)
            .AsSplitQuery()
            .FirstOrDefaultAsync(api => api.Id == id, cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, Guid? excludeId, CancellationToken cancellationToken) =>
        dbContext.Apis.AnyAsync(api => api.Slug == slug && api.Id != excludeId, cancellationToken);

    public async Task<PagedResponse<GatewayApi>> ListAsync(
        ApiStatus? status,
        string? search,
        PagingQuery paging,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Apis.AsNoTracking();
        if (status is not null)
        {
            query = query.Where(api => api.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(api => EF.Functions.ILike(api.Name, pattern) || EF.Functions.ILike(api.Slug, pattern));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await Sort(query, paging.Sort)
            .Skip((paging.Page - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .Include(api => api.Routes)
            .Include(api => api.Clusters)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return new PagedResponse<GatewayApi>
        {
            Items = items,
            Page = paging.Page,
            PageSize = paging.PageSize,
            TotalCount = total
        };
    }

    public Task<int> CountAsync(CancellationToken cancellationToken) => dbContext.Apis.CountAsync(cancellationToken);

    public async Task AddAsync(GatewayApi api, CancellationToken cancellationToken)
    {
        dbContext.Apis.Add(api);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task DeleteAsync(GatewayApi api, IReadOnlyCollection<GatewayCluster> ownedClusters, CancellationToken cancellationToken)
    {
        dbContext.Routes.RemoveRange(api.Routes);
        dbContext.Clusters.RemoveRange(ownedClusters);
        dbContext.Apis.Remove(api);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<GatewayApi> Sort(IQueryable<GatewayApi> query, string? sort) => sort?.Trim().ToLowerInvariant() switch
    {
        "name" => query.OrderBy(api => api.Name),
        "-name" => query.OrderByDescending(api => api.Name),
        "updatedat" => query.OrderBy(api => api.UpdatedAt),
        "slug" => query.OrderBy(api => api.Slug),
        _ => query.OrderByDescending(api => api.UpdatedAt)
    };
}
