using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Observability;
using FluentValidation;
using Gateway.Api.Data.Entities;
using Gateway.Api.Data.Repositories.Apis;
using Gateway.Api.Data.Repositories.Subscriptions;
using Gateway.Api.Errors.Apis;
using Gateway.Api.Errors.Config;
using Gateway.Api.Services.Authorization;
using Gateway.Api.Services.Proxy;
using Gateway.Api.Services.Subscriptions;
using ILogger = Serilog.ILogger;

namespace Gateway.Api.Services.Apis;

public sealed class ApiService(
    IGatewayApiRepository apiRepository,
    IGatewaySubscriptionRepository subscriptionRepository,
    IProxyConfigValidator proxyConfigValidator,
    IValidator<ApiInput> validator,
    ICurrentActor actor,
    TimeProvider timeProvider,
    IMapper mapper,
    ILogger logger) : IApiService
{
    public async Task<PagedResponse<ApiSummaryModel>> ListAsync(
        ApiStatus? status,
        string? search,
        PagingQuery paging,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var page = await apiRepository.ListAsync(status, search, paging.Normalize(), cancellationToken);
            return new PagedResponse<ApiSummaryModel>
            {
                Items = mapper.Map<List<ApiSummaryModel>>(page.Items),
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

    public async Task<Result<ApiDetailModel>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var api = await apiRepository.GetDetailsAsync(id, cancellationToken);
            return api is null
                ? Result<ApiDetailModel>.Failure(GatewayApiErrors.NotFound(id))
                : Result<ApiDetailModel>.Success(mapper.Map<ApiDetailModel>(api));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<IReadOnlyList<SubscriptionSummaryModel>>> ListSubscriptionsAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            if (await apiRepository.GetByIdAsync(id, cancellationToken) is null)
            {
                return Result<IReadOnlyList<SubscriptionSummaryModel>>.Failure(GatewayApiErrors.NotFound(id));
            }

            var subscriptions = await subscriptionRepository.ListByApiAsync(id, cancellationToken);
            return Result<IReadOnlyList<SubscriptionSummaryModel>>.Success(mapper.Map<List<SubscriptionSummaryModel>>(subscriptions));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<ApiDetailModel>> CreateAsync(ApiInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await validator.ValidateAndThrowAsync(input, cancellationToken);
            if (await apiRepository.SlugExistsAsync(input.Slug, null, cancellationToken))
            {
                return Result<ApiDetailModel>.Failure(GatewayApiErrors.SlugTaken(input.Slug));
            }

            var api = mapper.Map<GatewayApi>(input);
            api.Id = Guid.CreateVersion7();
            api.Status = ApiStatus.Draft;
            ActorStamp.Created(api, actor, timeProvider.GetUtcNow());
            await apiRepository.AddAsync(api, cancellationToken);

            logger.Here().Information("Created API {ApiId} with slug {Slug}", api.Id, api.Slug);
            return Result<ApiDetailModel>.Success(mapper.Map<ApiDetailModel>(api));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<ApiDetailModel>> UpdateAsync(Guid id, ApiInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await validator.ValidateAndThrowAsync(input, cancellationToken);
            var api = await apiRepository.GetDetailsAsync(id, cancellationToken);
            if (api is null)
            {
                return Result<ApiDetailModel>.Failure(GatewayApiErrors.NotFound(id));
            }

            if (await apiRepository.SlugExistsAsync(input.Slug, api.Id, cancellationToken))
            {
                return Result<ApiDetailModel>.Failure(GatewayApiErrors.SlugTaken(input.Slug));
            }

            mapper.Map(input, api);
            ActorStamp.Updated(api, actor, timeProvider.GetUtcNow());
            return await SaveAsync(api, cancellationToken);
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
            var api = await apiRepository.GetDetailsAsync(id, cancellationToken);
            if (api is null)
            {
                return Result.Failure(GatewayApiErrors.NotFound(id));
            }

            var ownedClusters = api.Clusters
                .Where(cluster => cluster.Routes.All(route => route.ApiId == api.Id))
                .ToList();
            await apiRepository.DeleteAsync(api, ownedClusters, cancellationToken);
            logger.Here().Information("Deleted API {ApiId} and {ClusterCount} owned clusters", api.Id, ownedClusters.Count);
            return Result.Success();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<ApiDetailModel>> PublishAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var api = await apiRepository.GetDetailsAsync(id, cancellationToken);
            if (api is null)
            {
                return Result<ApiDetailModel>.Failure(GatewayApiErrors.NotFound(id));
            }

            var routes = api.Routes.Where(route => route.Enabled).ToList();
            if (routes.Count == 0)
            {
                return Result<ApiDetailModel>.Failure(GatewayApiErrors.NoRoutes(id));
            }

            foreach (var route in routes)
            {
                route.Api = api;
            }

            var errors = await proxyConfigValidator.ValidateAsync(ProxyConfigFactory.Build(routes), cancellationToken);
            if (errors.Count > 0)
            {
                return Result<ApiDetailModel>.Failure(ConfigErrors.Invalid(errors));
            }

            api.Status = ApiStatus.Published;
            ActorStamp.Updated(api, actor, timeProvider.GetUtcNow());
            logger.Here().Information("Publishing API {ApiId} with {RouteCount} routes", api.Id, routes.Count);
            return await SaveAsync(api, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<ApiDetailModel>> DisableAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var api = await apiRepository.GetDetailsAsync(id, cancellationToken);
            if (api is null)
            {
                return Result<ApiDetailModel>.Failure(GatewayApiErrors.NotFound(id));
            }

            api.Status = ApiStatus.Disabled;
            ActorStamp.Updated(api, actor, timeProvider.GetUtcNow());
            logger.Here().Information("Disabling API {ApiId}", api.Id);
            return await SaveAsync(api, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task<Result<ApiDetailModel>> SaveAsync(GatewayApi api, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            if (!await apiRepository.TrySaveAsync(cancellationToken))
            {
                logger.Here().Warning("API {ApiId} was changed concurrently", api.Id);
                return Result<ApiDetailModel>.Failure(GatewayApiErrors.Changed(api.Id));
            }

            return Result<ApiDetailModel>.Success(mapper.Map<ApiDetailModel>(api));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
