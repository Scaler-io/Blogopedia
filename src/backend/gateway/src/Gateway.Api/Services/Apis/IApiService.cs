using Blogopedia.Contracts.Http;
using Gateway.Api.Data.Entities;
using Gateway.Api.Services.Subscriptions;

namespace Gateway.Api.Services.Apis;

public interface IApiService
{
    Task<PagedResponse<ApiSummaryModel>> ListAsync(ApiStatus? status, string? search, PagingQuery paging, CancellationToken cancellationToken);

    Task<Result<ApiDetailModel>> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<Result<IReadOnlyList<SubscriptionSummaryModel>>> ListSubscriptionsAsync(Guid id, CancellationToken cancellationToken);

    Task<Result<ApiDetailModel>> CreateAsync(ApiInput input, CancellationToken cancellationToken);

    Task<Result<ApiDetailModel>> UpdateAsync(Guid id, ApiInput input, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<Result<ApiDetailModel>> PublishAsync(Guid id, CancellationToken cancellationToken);

    Task<Result<ApiDetailModel>> DisableAsync(Guid id, CancellationToken cancellationToken);
}
