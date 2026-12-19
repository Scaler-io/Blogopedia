using Blogopedia.Contracts.Http;
using Gateway.Api.Data.Entities;

namespace Gateway.Api.Data.Repositories.Apis;

public interface IGatewayApiRepository
{
    Task<GatewayApi?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<GatewayApi?> GetDetailsAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> SlugExistsAsync(string slug, Guid? excludeId, CancellationToken cancellationToken);

    Task<PagedResponse<GatewayApi>> ListAsync(ApiStatus? status, string? search, PagingQuery paging, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    Task AddAsync(GatewayApi api, CancellationToken cancellationToken);

    Task<bool> TrySaveAsync(CancellationToken cancellationToken);

    Task DeleteAsync(GatewayApi api, IReadOnlyCollection<GatewayCluster> ownedClusters, CancellationToken cancellationToken);
}
