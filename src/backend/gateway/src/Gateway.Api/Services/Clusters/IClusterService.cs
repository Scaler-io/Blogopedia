using Blogopedia.Contracts.Http;

namespace Gateway.Api.Services.Clusters;

public interface IClusterService
{
    Task<PagedResponse<ClusterSummaryModel>> ListAsync(string? search, PagingQuery paging, CancellationToken cancellationToken);

    Task<Result<ClusterModel>> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<Result<ClusterModel>> CreateAsync(ClusterInput input, CancellationToken cancellationToken);

    Task<Result<ClusterModel>> UpdateAsync(Guid id, ClusterInput input, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
