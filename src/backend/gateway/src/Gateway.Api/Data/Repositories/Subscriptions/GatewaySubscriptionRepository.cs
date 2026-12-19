using Blogopedia.Contracts.Http;
using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Gateway.Api.Data.Repositories.Subscriptions;

public sealed class GatewaySubscriptionRepository(GatewayDbContext dbContext) : IGatewaySubscriptionRepository
{
    public Task<GatewaySubscription?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Subscriptions
            .Include(subscription => subscription.Apis)
                .ThenInclude(link => link.Api)
            .Include(subscription => subscription.Keys)
            .AsSplitQuery()
            .FirstOrDefaultAsync(subscription => subscription.Id == id, cancellationToken);

    public async Task<PagedResponse<GatewaySubscription>> ListAsync(
        SubscriptionStatus? status,
        Guid? apiId,
        string? search,
        PagingQuery paging,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Subscriptions.AsNoTracking();
        if (status is not null)
        {
            query = query.Where(subscription => subscription.Status == status);
        }

        if (apiId is not null)
        {
            query = query.Where(subscription => subscription.Apis.Any(link => link.ApiId == apiId));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(subscription =>
                EF.Functions.ILike(subscription.Name, pattern)
                || (subscription.Owner != null && EF.Functions.ILike(subscription.Owner, pattern)));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(subscription => subscription.UpdatedAt)
            .Skip((paging.Page - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .Include(subscription => subscription.Apis)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return new PagedResponse<GatewaySubscription>
        {
            Items = items,
            Page = paging.Page,
            PageSize = paging.PageSize,
            TotalCount = total
        };
    }

    public async Task<IReadOnlyList<GatewaySubscription>> ListByApiAsync(Guid apiId, CancellationToken cancellationToken) =>
        await dbContext.Subscriptions
            .AsNoTracking()
            .Where(subscription => subscription.Apis.Any(link => link.ApiId == apiId))
            .Include(subscription => subscription.Apis)
            .OrderBy(subscription => subscription.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GatewaySubscription>> ListForKeySnapshotAsync(CancellationToken cancellationToken) =>
        await dbContext.Subscriptions
            .AsNoTracking()
            .Where(subscription => subscription.Status != SubscriptionStatus.Revoked)
            .Include(subscription => subscription.Apis)
            .Include(subscription => subscription.Keys.Where(key => key.RevokedAt == null))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) => dbContext.Subscriptions.CountAsync(cancellationToken);

    public Task<int> CountExistingApisAsync(IReadOnlyCollection<Guid> apiIds, CancellationToken cancellationToken) =>
        dbContext.Apis.CountAsync(api => apiIds.Contains(api.Id), cancellationToken);

    public async Task AddAsync(GatewaySubscription subscription, CancellationToken cancellationToken)
    {
        dbContext.Subscriptions.Add(subscription);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public void AddKey(GatewaySubscriptionKey key) => dbContext.SubscriptionKeys.Add(key);

    public Task SaveAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);

    public async Task DeleteAsync(GatewaySubscription subscription, CancellationToken cancellationToken)
    {
        dbContext.Subscriptions.Remove(subscription);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
