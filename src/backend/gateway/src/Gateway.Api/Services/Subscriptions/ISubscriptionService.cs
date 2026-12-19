using Blogopedia.Contracts.Http;
using Gateway.Api.Data.Entities;

namespace Gateway.Api.Services.Subscriptions;

public interface ISubscriptionService
{
    Task<PagedResponse<SubscriptionSummaryModel>> ListAsync(
        SubscriptionStatus? status,
        Guid? apiId,
        string? search,
        PagingQuery paging,
        CancellationToken cancellationToken);

    Task<Result<SubscriptionModel>> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<Result<SubscriptionCreatedModel>> CreateAsync(SubscriptionInput input, CancellationToken cancellationToken);

    Task<Result<SubscriptionModel>> UpdateAsync(Guid id, SubscriptionInput input, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<Result<SubscriptionModel>> SetApisAsync(Guid id, SubscriptionApisInput input, CancellationToken cancellationToken);

    Task<Result<SubscriptionKeySecretModel>> RegenerateKeyAsync(Guid id, SubscriptionKeySlot slot, CancellationToken cancellationToken);

    Task<Result<SubscriptionModel>> SetStatusAsync(Guid id, SubscriptionStatus status, CancellationToken cancellationToken);
}
