using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Observability;
using FluentValidation;
using Gateway.Api.Data.Entities;
using Gateway.Api.Data.Repositories.Apis;
using Gateway.Api.Data.Repositories.Clusters;
using Gateway.Api.Errors.Clusters;
using Gateway.Api.Errors.Config;
using Gateway.Api.Services.Authorization;
using Gateway.Api.Services.Proxy;
using ILogger = Serilog.ILogger;

namespace Gateway.Api.Services.Clusters;

public sealed class ClusterService(
    IGatewayClusterRepository clusterRepository,
    IGatewayApiRepository apiRepository,
    IProxyConfigValidator proxyConfigValidator,
    IValidator<ClusterInput> validator,
    ICurrentActor actor,
    TimeProvider timeProvider,
    IMapper mapper,
    ILogger logger) : IClusterService
{
    public async Task<PagedResponse<ClusterSummaryModel>> ListAsync(string? search, PagingQuery paging, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var page = await clusterRepository.ListAsync(search, paging.Normalize(), cancellationToken);
            return new PagedResponse<ClusterSummaryModel>
            {
                Items = mapper.Map<List<ClusterSummaryModel>>(page.Items),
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

    public async Task<Result<ClusterModel>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var cluster = await clusterRepository.GetByIdAsync(id, cancellationToken);
            return cluster is null
                ? Result<ClusterModel>.Failure(ClusterErrors.NotFound(id))
                : Result<ClusterModel>.Success(mapper.Map<ClusterModel>(cluster));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<ClusterModel>> CreateAsync(ClusterInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await validator.ValidateAndThrowAsync(input, cancellationToken);
            if (await clusterRepository.ClusterIdExistsAsync(input.ClusterId, null, cancellationToken))
            {
                return Result<ClusterModel>.Failure(ClusterErrors.ClusterIdTaken(input.ClusterId));
            }

            if (input.ApiId is { } apiId && await apiRepository.GetByIdAsync(apiId, cancellationToken) is null)
            {
                return Result<ClusterModel>.Failure(ClusterErrors.ApiNotFound(apiId));
            }

            var cluster = mapper.Map<GatewayCluster>(input);
            cluster.Id = Guid.CreateVersion7();
            cluster.Destinations = input.Destinations.Select(ToDestination).ToList();

            var errors = await DryRunAsync(cluster, cancellationToken);
            if (errors.Count > 0)
            {
                return Result<ClusterModel>.Failure(ConfigErrors.Invalid(errors));
            }

            ActorStamp.Created(cluster, actor, timeProvider.GetUtcNow());
            await clusterRepository.AddAsync(cluster, cancellationToken);
            logger.Here().Information("Created cluster {ClusterId}", cluster.ClusterId);
            return Result<ClusterModel>.Success(mapper.Map<ClusterModel>(cluster));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<ClusterModel>> UpdateAsync(Guid id, ClusterInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await validator.ValidateAndThrowAsync(input, cancellationToken);
            var cluster = await clusterRepository.GetByIdAsync(id, cancellationToken);
            if (cluster is null)
            {
                return Result<ClusterModel>.Failure(ClusterErrors.NotFound(id));
            }

            if (await clusterRepository.ClusterIdExistsAsync(input.ClusterId, cluster.Id, cancellationToken))
            {
                return Result<ClusterModel>.Failure(ClusterErrors.ClusterIdTaken(input.ClusterId));
            }

            if (input.ApiId is { } apiId && await apiRepository.GetByIdAsync(apiId, cancellationToken) is null)
            {
                return Result<ClusterModel>.Failure(ClusterErrors.ApiNotFound(apiId));
            }

            mapper.Map(input, cluster);
            SyncDestinations(cluster, input.Destinations);

            var errors = await DryRunAsync(cluster, cancellationToken);
            if (errors.Count > 0)
            {
                return Result<ClusterModel>.Failure(ConfigErrors.Invalid(errors));
            }

            ActorStamp.Updated(cluster, actor, timeProvider.GetUtcNow());
            await clusterRepository.SaveAsync(cancellationToken);
            logger.Here().Information("Updated cluster {ClusterId}", cluster.ClusterId);
            return Result<ClusterModel>.Success(mapper.Map<ClusterModel>(cluster));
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
            var cluster = await clusterRepository.GetByIdAsync(id, cancellationToken);
            if (cluster is null)
            {
                return Result.Failure(ClusterErrors.NotFound(id));
            }

            if (cluster.Routes.Count > 0)
            {
                return Result.Failure(ClusterErrors.InUse(cluster.ClusterId, cluster.Routes.Count));
            }

            await clusterRepository.DeleteAsync(cluster, cancellationToken);
            logger.Here().Information("Deleted cluster {ClusterId}", cluster.ClusterId);
            return Result.Success();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private GatewayDestination ToDestination(DestinationInput input)
    {
        var destination = mapper.Map<GatewayDestination>(input);
        destination.Id = Guid.CreateVersion7();
        return destination;
    }

    private void SyncDestinations(GatewayCluster cluster, IReadOnlyCollection<DestinationInput> inputs)
    {
        var byName = inputs.ToDictionary(input => input.Name, StringComparer.OrdinalIgnoreCase);
        cluster.Destinations.RemoveAll(destination => !byName.ContainsKey(destination.Name));
        foreach (var input in inputs)
        {
            var existing = cluster.Destinations.FirstOrDefault(destination =>
                string.Equals(destination.Name, input.Name, StringComparison.OrdinalIgnoreCase));
            if (existing is null)
            {
                cluster.Destinations.Add(ToDestination(input));
            }
            else
            {
                mapper.Map(input, existing);
            }
        }
    }

    private Task<IReadOnlyList<string>> DryRunAsync(GatewayCluster cluster, CancellationToken cancellationToken) =>
        proxyConfigValidator.ValidateAsync(new ProxyConfigSnapshot([], [ProxyConfigFactory.ToClusterConfig(cluster)]), cancellationToken);
}
