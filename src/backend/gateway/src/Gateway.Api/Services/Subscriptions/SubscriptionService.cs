using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Observability;
using FluentValidation;
using Gateway.Api.Data.Entities;
using Gateway.Api.Data.Repositories.Subscriptions;
using Gateway.Api.Errors.Subscriptions;
using Gateway.Api.Services.Authorization;
using ILogger = Serilog.ILogger;

namespace Gateway.Api.Services.Subscriptions;

public sealed class SubscriptionService(
    IGatewaySubscriptionRepository subscriptionRepository,
    IValidator<SubscriptionInput> validator,
    IValidator<SubscriptionApisInput> apisValidator,
    ICurrentActor actor,
    TimeProvider timeProvider,
    IMapper mapper,
    ILogger logger) : ISubscriptionService
{
    public async Task<PagedResponse<SubscriptionSummaryModel>> ListAsync(
        SubscriptionStatus? status,
        Guid? apiId,
        string? search,
        PagingQuery paging,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var page = await subscriptionRepository.ListAsync(status, apiId, search, paging.Normalize(), cancellationToken);
            return new PagedResponse<SubscriptionSummaryModel>
            {
                Items = mapper.Map<List<SubscriptionSummaryModel>>(page.Items),
                Page = page.Page,
                PageSize = page.PageSize,
                TotalCount = page.TotalCount
            };
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<SubscriptionModel>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var subscription = await subscriptionRepository.GetByIdAsync(id, cancellationToken);
            return subscription is null
                ? Result<SubscriptionModel>.Failure(SubscriptionErrors.NotFound(id))
                : Result<SubscriptionModel>.Success(mapper.Map<SubscriptionModel>(subscription));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<SubscriptionCreatedModel>> CreateAsync(SubscriptionInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await validator.ValidateAndThrowAsync(input, cancellationToken);
            if (!await ApisExistAsync(input.ApiIds, cancellationToken))
            {
                return Result<SubscriptionCreatedModel>.Failure(SubscriptionErrors.UnknownApis());
            }

            var now = timeProvider.GetUtcNow();
            var subscription = new GatewaySubscription
            {
                Id = Guid.CreateVersion7(),
                Status = SubscriptionStatus.Active
            };
            Apply(subscription, input);
            subscription.Apis = input.ApiIds.Select(apiId => new GatewaySubscriptionApi { SubscriptionId = subscription.Id, ApiId = apiId }).ToList();

            var primaryKey = SubscriptionKeyHasher.Generate();
            var secondaryKey = SubscriptionKeyHasher.Generate();
            subscription.Keys =
            [
                NewKey(subscription.Id, SubscriptionKeySlot.Primary, primaryKey, now),
                NewKey(subscription.Id, SubscriptionKeySlot.Secondary, secondaryKey, now)
            ];
            ActorStamp.Created(subscription, actor, now);
            await subscriptionRepository.AddAsync(subscription, cancellationToken);

            var saved = await subscriptionRepository.GetByIdAsync(subscription.Id, cancellationToken);
            logger.Here().Information("Created subscription {SubscriptionId} for {ApiCount} APIs", subscription.Id, input.ApiIds.Count);
            return Result<SubscriptionCreatedModel>.Success(new SubscriptionCreatedModel
            {
                Subscription = mapper.Map<SubscriptionModel>(saved ?? subscription),
                PrimaryKey = primaryKey,
                SecondaryKey = secondaryKey
            });
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<SubscriptionModel>> UpdateAsync(Guid id, SubscriptionInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await validator.ValidateAndThrowAsync(input, cancellationToken);
            var subscription = await subscriptionRepository.GetByIdAsync(id, cancellationToken);
            if (subscription is null)
            {
                return Result<SubscriptionModel>.Failure(SubscriptionErrors.NotFound(id));
            }

            if (subscription.Status == SubscriptionStatus.Revoked)
            {
                return Result<SubscriptionModel>.Failure(SubscriptionErrors.Revoked(id));
            }

            if (!await ApisExistAsync(input.ApiIds, cancellationToken))
            {
                return Result<SubscriptionModel>.Failure(SubscriptionErrors.UnknownApis());
            }

            Apply(subscription, input);
            SyncApis(subscription, input.ApiIds);
            ActorStamp.Updated(subscription, actor, timeProvider.GetUtcNow());
            return await SaveAndReloadAsync(subscription, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var subscription = await subscriptionRepository.GetByIdAsync(id, cancellationToken);
            if (subscription is null)
            {
                return Result.Failure(SubscriptionErrors.NotFound(id));
            }

            await subscriptionRepository.DeleteAsync(subscription, cancellationToken);
            logger.Here().Information("Deleted subscription {SubscriptionId}", id);
            return Result.Success();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<SubscriptionModel>> SetApisAsync(Guid id, SubscriptionApisInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await apisValidator.ValidateAndThrowAsync(input, cancellationToken);
            var subscription = await subscriptionRepository.GetByIdAsync(id, cancellationToken);
            if (subscription is null)
            {
                return Result<SubscriptionModel>.Failure(SubscriptionErrors.NotFound(id));
            }

            if (subscription.Status == SubscriptionStatus.Revoked)
            {
                return Result<SubscriptionModel>.Failure(SubscriptionErrors.Revoked(id));
            }

            if (!await ApisExistAsync(input.ApiIds, cancellationToken))
            {
                return Result<SubscriptionModel>.Failure(SubscriptionErrors.UnknownApis());
            }

            SyncApis(subscription, input.ApiIds);
            ActorStamp.Updated(subscription, actor, timeProvider.GetUtcNow());
            logger.Here().Information("Subscription {SubscriptionId} now covers {ApiCount} APIs", id, input.ApiIds.Count);
            return await SaveAndReloadAsync(subscription, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<SubscriptionKeySecretModel>> RegenerateKeyAsync(Guid id, SubscriptionKeySlot slot, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var subscription = await subscriptionRepository.GetByIdAsync(id, cancellationToken);
            if (subscription is null)
            {
                return Result<SubscriptionKeySecretModel>.Failure(SubscriptionErrors.NotFound(id));
            }

            if (subscription.Status == SubscriptionStatus.Revoked)
            {
                return Result<SubscriptionKeySecretModel>.Failure(SubscriptionErrors.Revoked(id));
            }

            var now = timeProvider.GetUtcNow();
            foreach (var existing in subscription.Keys.Where(key => key.Slot == slot && key.RevokedAt is null))
            {
                existing.RevokedAt = now;
            }

            var plaintext = SubscriptionKeyHasher.Generate();
            var key = NewKey(subscription.Id, slot, plaintext, now);
            subscriptionRepository.AddKey(key);
            ActorStamp.Updated(subscription, actor, now);
            await subscriptionRepository.SaveAsync(cancellationToken);

            logger.Here().Information("Regenerated {Slot} key for subscription {SubscriptionId}", slot, id);
            return Result<SubscriptionKeySecretModel>.Success(new SubscriptionKeySecretModel
            {
                SubscriptionId = subscription.Id,
                Slot = slot,
                Key = plaintext,
                KeyHint = key.KeyHint
            });
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<SubscriptionModel>> SetStatusAsync(Guid id, SubscriptionStatus status, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var subscription = await subscriptionRepository.GetByIdAsync(id, cancellationToken);
            if (subscription is null)
            {
                return Result<SubscriptionModel>.Failure(SubscriptionErrors.NotFound(id));
            }

            if (subscription.Status == SubscriptionStatus.Revoked && status != SubscriptionStatus.Revoked)
            {
                return Result<SubscriptionModel>.Failure(SubscriptionErrors.Revoked(id));
            }

            var now = timeProvider.GetUtcNow();
            subscription.Status = status;
            if (status == SubscriptionStatus.Revoked)
            {
                foreach (var key in subscription.Keys.Where(key => key.RevokedAt is null))
                {
                    key.RevokedAt = now;
                }
            }

            ActorStamp.Updated(subscription, actor, now);
            logger.Here().Information("Subscription {SubscriptionId} status set to {Status}", id, status);
            return await SaveAndReloadAsync(subscription, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private static void Apply(GatewaySubscription subscription, SubscriptionInput input)
    {
        subscription.Name = input.Name.Trim();
        subscription.Owner = input.Owner;
        subscription.ContactEmail = input.ContactEmail;
        subscription.Description = input.Description;
        subscription.ExpiresAt = input.ExpiresAt;
    }

    private static void SyncApis(GatewaySubscription subscription, IReadOnlyCollection<Guid> apiIds)
    {
        var wanted = apiIds.ToHashSet();
        subscription.Apis.RemoveAll(link => !wanted.Contains(link.ApiId));
        foreach (var apiId in wanted.Where(apiId => subscription.Apis.All(link => link.ApiId != apiId)))
        {
            subscription.Apis.Add(new GatewaySubscriptionApi { SubscriptionId = subscription.Id, ApiId = apiId });
        }
    }

    private static GatewaySubscriptionKey NewKey(Guid subscriptionId, SubscriptionKeySlot slot, string plaintext, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        SubscriptionId = subscriptionId,
        Slot = slot,
        KeyHash = SubscriptionKeyHasher.Hash(plaintext),
        KeyHint = SubscriptionKeyHasher.Hint(plaintext),
        CreatedAt = now
    };

    private async Task<bool> ApisExistAsync(IReadOnlyCollection<Guid> apiIds, CancellationToken cancellationToken) =>
        apiIds.Count == 0 || await subscriptionRepository.CountExistingApisAsync(apiIds, cancellationToken) == apiIds.Count;

    private async Task<Result<SubscriptionModel>> SaveAndReloadAsync(GatewaySubscription subscription, CancellationToken cancellationToken)
    {
        await subscriptionRepository.SaveAsync(cancellationToken);
        var saved = await subscriptionRepository.GetByIdAsync(subscription.Id, cancellationToken);
        return Result<SubscriptionModel>.Success(mapper.Map<SubscriptionModel>(saved ?? subscription));
    }
}
