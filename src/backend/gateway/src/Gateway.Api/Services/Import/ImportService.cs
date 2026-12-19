using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Observability;
using FluentValidation;
using Gateway.Api.Clients.OpenApi;
using Gateway.Api.Data.Entities;
using Gateway.Api.Data.Repositories.Apis;
using Gateway.Api.Data.Repositories.Clusters;
using Gateway.Api.Data.Repositories.Routes;
using Gateway.Api.Errors.Apis;
using Gateway.Api.Errors.Clusters;
using Gateway.Api.Errors.Config;
using Gateway.Api.Errors.Import;
using Gateway.Api.Errors.Routes;
using Gateway.Api.Services.Apis;
using Gateway.Api.Services.Authorization;
using Gateway.Api.Services.Clusters;
using Gateway.Api.Services.Proxy;
using Gateway.Api.Services.Routes;
using ILogger = Serilog.ILogger;

namespace Gateway.Api.Services.Import;

public sealed class ImportService(
    IOpenApiDocumentClient documentClient,
    IGatewayApiRepository apiRepository,
    IGatewayClusterRepository clusterRepository,
    IGatewayRouteRepository routeRepository,
    IProxyConfigValidator proxyConfigValidator,
    IValidator<ImportPreviewInput> previewValidator,
    IValidator<ImportDraftModel> draftValidator,
    IValidator<ReimportInput> reimportValidator,
    ICurrentActor actor,
    TimeProvider timeProvider,
    IMapper mapper,
    ILogger logger) : IImportService
{
    public async Task<Result<ImportDraftModel>> PreviewAsync(ImportPreviewInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await previewValidator.ValidateAndThrowAsync(input, cancellationToken);
            var result = await GenerateAsync(new Uri(input.OpenApiUrl), input, cancellationToken);
            if (result.IsSuccess)
            {
                logger.Here().Information(
                    "Previewed import of {Url} with {RouteCount} routes and {WarningCount} warnings",
                    input.OpenApiUrl,
                    result.Value.Routes.Count,
                    result.Value.Warnings.Count);
            }

            return result;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<ApiDetailModel>> SaveAsync(ImportDraftModel draft, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await draftValidator.ValidateAndThrowAsync(draft, cancellationToken);
            var conflict = await FindConflictAsync(draft, cancellationToken);
            if (conflict is not null)
            {
                return Result<ApiDetailModel>.Failure(conflict);
            }

            var now = timeProvider.GetUtcNow();
            var api = mapper.Map<GatewayApi>(draft.Api);
            api.Id = Guid.CreateVersion7();
            api.Status = ApiStatus.Draft;
            api.LastImportedAt = now;
            ActorStamp.Created(api, actor, now);

            var cluster = NewCluster(draft.Cluster, api.Id, now);
            api.Clusters = [cluster];
            api.Routes = draft.Routes.Select(input => NewRoute(input, api, cluster, now)).ToList();

            var errors = await proxyConfigValidator.ValidateAsync(ProxyConfigFactory.Build(api.Routes), cancellationToken);
            if (errors.Count > 0)
            {
                return Result<ApiDetailModel>.Failure(ConfigErrors.Invalid(errors));
            }

            await apiRepository.AddAsync(api, cancellationToken);
            logger.Here().Information("Imported API {ApiId} with {RouteCount} routes", api.Id, api.Routes.Count);
            var saved = await apiRepository.GetDetailsAsync(api.Id, cancellationToken);
            return Result<ApiDetailModel>.Success(mapper.Map<ApiDetailModel>(saved ?? api));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<ReimportDiffModel>> ReimportAsync(Guid apiId, ReimportInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await reimportValidator.ValidateAndThrowAsync(input, cancellationToken);
            var api = await apiRepository.GetDetailsAsync(apiId, cancellationToken);
            if (api is null)
            {
                return Result<ReimportDiffModel>.Failure(GatewayApiErrors.NotFound(apiId));
            }

            if (string.IsNullOrWhiteSpace(api.OpenApiUrl))
            {
                return Result<ReimportDiffModel>.Failure(ImportErrors.NoOpenApiUrl(apiId));
            }

            var preview = new ImportPreviewInput
            {
                OpenApiUrl = api.OpenApiUrl,
                Name = api.Name,
                Slug = api.Slug,
                RouteMode = input.RouteMode,
                PathPrefix = input.PathPrefix,
                DefaultAuthPolicy = input.DefaultAuthPolicy
            };
            var generated = await GenerateAsync(new Uri(api.OpenApiUrl), preview, cancellationToken);
            if (!generated.IsSuccess)
            {
                return Result<ReimportDiffModel>.Failure(generated.Error);
            }

            var diff = Diff(api, generated.Value);
            if (input.Apply && diff.Added.Count > 0)
            {
                var applied = await ApplyAsync(api, generated.Value, diff.Added, cancellationToken);
                if (!applied.IsSuccess)
                {
                    return Result<ReimportDiffModel>.Failure(applied.Error);
                }

                diff.Applied = true;
            }

            logger.Here().Information(
                "Reimport of API {ApiId}: {Added} added, {Removed} removed, {Unchanged} unchanged, applied {Applied}",
                apiId,
                diff.Added.Count,
                diff.Removed.Count,
                diff.Unchanged.Count,
                diff.Applied);
            return Result<ReimportDiffModel>.Success(diff);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task<Result<ImportDraftModel>> GenerateAsync(Uri url, ImportPreviewInput input, CancellationToken cancellationToken)
    {
        var document = await documentClient.FetchAsync(url, cancellationToken);
        if (!document.IsSuccess)
        {
            return Result<ImportDraftModel>.Failure(document.Error);
        }

        var draft = OpenApiRouteGenerator.Generate(document.Value, url, input);
        return draft.Routes.Count == 0
            ? Result<ImportDraftModel>.Failure(ImportErrors.DocumentInvalid("The document has no operations that can be published."))
            : Result<ImportDraftModel>.Success(draft);
    }

    private async Task<ApiError?> FindConflictAsync(ImportDraftModel draft, CancellationToken cancellationToken)
    {
        if (await apiRepository.SlugExistsAsync(draft.Api.Slug, null, cancellationToken))
        {
            return GatewayApiErrors.SlugTaken(draft.Api.Slug);
        }

        if (await clusterRepository.ClusterIdExistsAsync(draft.Cluster.ClusterId, null, cancellationToken))
        {
            return ClusterErrors.ClusterIdTaken(draft.Cluster.ClusterId);
        }

        var taken = await routeRepository.ListRouteIdsAsync(draft.Routes.Select(route => route.RouteId), cancellationToken);
        return taken.Count > 0 ? RouteErrors.RouteIdTaken(taken[0]) : null;
    }

    private ReimportDiffModel Diff(GatewayApi api, ImportDraftModel draft)
    {
        var existing = api.Routes
            .GroupBy(route => OpenApiRouteGenerator.RouteKey(route.Match.Path, route.Match.Methods), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var generated = draft.Routes
            .GroupBy(route => OpenApiRouteGenerator.RouteKey(route.Match.Path, route.Match.Methods), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        return new ReimportDiffModel
        {
            ApiId = api.Id,
            Added = generated.Where(entry => !existing.ContainsKey(entry.Key)).Select(entry => entry.Value).ToList(),
            Removed = mapper.Map<List<RouteModel>>(existing.Where(entry => !generated.ContainsKey(entry.Key)).Select(entry => entry.Value)),
            Unchanged = existing.Where(entry => generated.ContainsKey(entry.Key)).Select(entry => entry.Value.RouteId).ToList(),
            Warnings = draft.Warnings
        };
    }

    private async Task<Result> ApplyAsync(GatewayApi api, ImportDraftModel draft, IReadOnlyList<RouteInput> added, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var cluster = api.Clusters.FirstOrDefault(item => item.ClusterId == draft.Cluster.ClusterId)
            ?? api.Clusters.FirstOrDefault();
        if (cluster is null)
        {
            if (await clusterRepository.ClusterIdExistsAsync(draft.Cluster.ClusterId, null, cancellationToken))
            {
                return Result.Failure(ClusterErrors.ClusterIdTaken(draft.Cluster.ClusterId));
            }

            cluster = NewCluster(draft.Cluster, api.Id, now);
            api.Clusters.Add(cluster);
        }

        var takenIds = (await routeRepository.ListRouteIdsAsync(added.Select(route => route.RouteId), cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var newRoutes = new List<GatewayRoute>();
        foreach (var input in added)
        {
            input.ClusterId = cluster.ClusterId;
            input.RouteId = UniqueRouteId(input.RouteId, takenIds);
            newRoutes.Add(NewRoute(input, api, cluster, now));
        }

        var errors = await proxyConfigValidator.ValidateAsync(ProxyConfigFactory.Build(newRoutes), cancellationToken);
        if (errors.Count > 0)
        {
            return Result.Failure(ConfigErrors.Invalid(errors));
        }

        api.Routes.AddRange(newRoutes);
        api.LastImportedAt = now;
        ActorStamp.Updated(api, actor, now);
        return await apiRepository.TrySaveAsync(cancellationToken)
            ? Result.Success()
            : Result.Failure(GatewayApiErrors.Changed(api.Id));
    }

    private GatewayCluster NewCluster(ClusterInput input, Guid apiId, DateTimeOffset now)
    {
        var cluster = mapper.Map<GatewayCluster>(input);
        cluster.Id = Guid.CreateVersion7();
        cluster.ApiId = apiId;
        cluster.Destinations = input.Destinations.Select(destination =>
        {
            var entity = mapper.Map<GatewayDestination>(destination);
            entity.Id = Guid.CreateVersion7();
            return entity;
        }).ToList();
        ActorStamp.Created(cluster, actor, now);
        return cluster;
    }

    private GatewayRoute NewRoute(RouteInput input, GatewayApi api, GatewayCluster cluster, DateTimeOffset now)
    {
        var route = mapper.Map<GatewayRoute>(input);
        route.Id = Guid.CreateVersion7();
        route.ApiId = api.Id;
        route.Api = api;
        route.GatewayClusterId = cluster.Id;
        route.Cluster = cluster;
        ActorStamp.Created(route, actor, now);
        return route;
    }

    private static string UniqueRouteId(string candidate, HashSet<string> taken)
    {
        var unique = candidate;
        for (var suffix = 2; !taken.Add(unique); suffix++)
        {
            unique = $"{candidate}-{suffix}";
        }

        return unique;
    }
}
