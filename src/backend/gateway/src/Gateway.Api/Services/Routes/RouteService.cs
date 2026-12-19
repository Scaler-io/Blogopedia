using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Observability;
using FluentValidation;
using Gateway.Api.Data.Entities;
using Gateway.Api.Data.Repositories.Apis;
using Gateway.Api.Data.Repositories.Clusters;
using Gateway.Api.Data.Repositories.Routes;
using Gateway.Api.Errors.Apis;
using Gateway.Api.Errors.Config;
using Gateway.Api.Errors.Routes;
using Gateway.Api.Services.Authorization;
using Gateway.Api.Services.Proxy;
using ILogger = Serilog.ILogger;

namespace Gateway.Api.Services.Routes;

public sealed class RouteService(
    IGatewayApiRepository apiRepository,
    IGatewayRouteRepository routeRepository,
    IGatewayClusterRepository clusterRepository,
    IProxyConfigValidator proxyConfigValidator,
    IValidator<RouteInput> validator,
    ICurrentActor actor,
    TimeProvider timeProvider,
    IMapper mapper,
    ILogger logger) : IRouteService
{
    public async Task<Result<IReadOnlyList<RouteModel>>> ListAsync(Guid apiId, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            if (await apiRepository.GetByIdAsync(apiId, cancellationToken) is null)
            {
                return Result<IReadOnlyList<RouteModel>>.Failure(GatewayApiErrors.NotFound(apiId));
            }

            var routes = await routeRepository.ListByApiAsync(apiId, cancellationToken);
            return Result<IReadOnlyList<RouteModel>>.Success(mapper.Map<List<RouteModel>>(routes));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<RouteModel>> GetAsync(Guid apiId, Guid id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var route = await routeRepository.GetAsync(apiId, id, cancellationToken);
            return route is null
                ? Result<RouteModel>.Failure(RouteErrors.NotFound(apiId, id))
                : Result<RouteModel>.Success(mapper.Map<RouteModel>(route));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<RouteModel>> CreateAsync(Guid apiId, RouteInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await validator.ValidateAndThrowAsync(input, cancellationToken);
            var api = await apiRepository.GetByIdAsync(apiId, cancellationToken);
            if (api is null)
            {
                return Result<RouteModel>.Failure(GatewayApiErrors.NotFound(apiId));
            }

            if (await routeRepository.RouteIdExistsAsync(input.RouteId, null, cancellationToken))
            {
                return Result<RouteModel>.Failure(RouteErrors.RouteIdTaken(input.RouteId));
            }

            var cluster = await clusterRepository.GetByClusterIdAsync(input.ClusterId, cancellationToken);
            if (cluster is null)
            {
                return Result<RouteModel>.Failure(RouteErrors.ClusterNotFound(input.ClusterId));
            }

            var route = mapper.Map<GatewayRoute>(input);
            route.Id = Guid.CreateVersion7();
            route.ApiId = api.Id;
            route.GatewayClusterId = cluster.Id;
            route.Cluster = cluster;

            var errors = await DryRunAsync(api, route, cluster, cancellationToken);
            if (errors.Count > 0)
            {
                return Result<RouteModel>.Failure(ConfigErrors.Invalid(errors));
            }

            var now = timeProvider.GetUtcNow();
            ActorStamp.Created(route, actor, now);
            ActorStamp.Updated(api, actor, now);
            await routeRepository.AddAsync(route, cancellationToken);

            logger.Here().Information("Created route {RouteId} on API {ApiId}", route.RouteId, api.Id);
            return Result<RouteModel>.Success(mapper.Map<RouteModel>(route));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<RouteModel>> UpdateAsync(Guid apiId, Guid id, RouteInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await validator.ValidateAndThrowAsync(input, cancellationToken);
            var api = await apiRepository.GetByIdAsync(apiId, cancellationToken);
            var route = await routeRepository.GetAsync(apiId, id, cancellationToken);
            if (api is null || route is null)
            {
                return Result<RouteModel>.Failure(RouteErrors.NotFound(apiId, id));
            }

            if (await routeRepository.RouteIdExistsAsync(input.RouteId, route.Id, cancellationToken))
            {
                return Result<RouteModel>.Failure(RouteErrors.RouteIdTaken(input.RouteId));
            }

            var cluster = await clusterRepository.GetByClusterIdAsync(input.ClusterId, cancellationToken);
            if (cluster is null)
            {
                return Result<RouteModel>.Failure(RouteErrors.ClusterNotFound(input.ClusterId));
            }

            mapper.Map(input, route);
            route.GatewayClusterId = cluster.Id;
            route.Cluster = cluster;

            var errors = await DryRunAsync(api, route, cluster, cancellationToken);
            if (errors.Count > 0)
            {
                return Result<RouteModel>.Failure(ConfigErrors.Invalid(errors));
            }

            var now = timeProvider.GetUtcNow();
            ActorStamp.Updated(route, actor, now);
            ActorStamp.Updated(api, actor, now);
            await routeRepository.SaveAsync(cancellationToken);

            logger.Here().Information("Updated route {RouteId} on API {ApiId}", route.RouteId, api.Id);
            return Result<RouteModel>.Success(mapper.Map<RouteModel>(route));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result> DeleteAsync(Guid apiId, Guid id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var api = await apiRepository.GetByIdAsync(apiId, cancellationToken);
            var route = await routeRepository.GetAsync(apiId, id, cancellationToken);
            if (api is null || route is null)
            {
                return Result.Failure(RouteErrors.NotFound(apiId, id));
            }

            ActorStamp.Updated(api, actor, timeProvider.GetUtcNow());
            await routeRepository.DeleteAsync(route, cancellationToken);
            logger.Here().Information("Deleted route {RouteId} from API {ApiId}", route.RouteId, api.Id);
            return Result.Success();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private Task<IReadOnlyList<string>> DryRunAsync(GatewayApi api, GatewayRoute route, GatewayCluster cluster, CancellationToken cancellationToken) =>
        proxyConfigValidator.ValidateAsync(
            new ProxyConfigSnapshot(
                [ProxyConfigFactory.ToRouteConfig(route, cluster.ClusterId, api.Id, api.SubscriptionRequired)],
                [ProxyConfigFactory.ToClusterConfig(cluster)]),
            cancellationToken);
}
