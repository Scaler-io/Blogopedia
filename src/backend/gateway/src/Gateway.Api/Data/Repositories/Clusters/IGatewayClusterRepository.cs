using Blogopedia.Contracts.Http;
using Gateway.Api.Data.Entities;

namespace Gateway.Api.Data.Repositories.Clusters;

public interface IGatewayClusterRepository
{
    Task<GatewayCluster?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<GatewayCluster?> GetByClusterIdAsync(string clusterId, CancellationToken cancellationToken);

    Task<bool> ClusterIdExistsAsync(string clusterId, Guid? excludeId, CancellationToken cancellationToken);

    Task<PagedResponse<GatewayCluster>> ListAsync(string? search, PagingQuery paging, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    Task AddAsync(GatewayCluster cluster, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);

    Task DeleteAsync(GatewayCluster cluster, CancellationToken cancellationToken);
}
