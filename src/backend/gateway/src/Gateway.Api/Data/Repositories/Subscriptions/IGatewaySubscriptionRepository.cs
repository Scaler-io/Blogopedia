using Blogopedia.Contracts.Http;
using Gateway.Api.Data.Entities;

namespace Gateway.Api.Data.Repositories.Subscriptions;

public interface IGatewaySubscriptionRepository
{
    Task<GatewaySubscription?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResponse<GatewaySubscription>> ListAsync(
        SubscriptionStatus? status,
        Guid? apiId,
        string? search,
        PagingQuery paging,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<GatewaySubscription>> ListByApiAsync(Guid apiId, CancellationToken cancellationToken);

    Task<IReadOnlyList<GatewaySubscription>> ListForKeySnapshotAsync(CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    Task<int> CountExistingApisAsync(IReadOnlyCollection<Guid> apiIds, CancellationToken cancellationToken);

    Task AddAsync(GatewaySubscription subscription, CancellationToken cancellationToken);

    void AddKey(GatewaySubscriptionKey key);

    Task SaveAsync(CancellationToken cancellationToken);

    Task DeleteAsync(GatewaySubscription subscription, CancellationToken cancellationToken);
}
