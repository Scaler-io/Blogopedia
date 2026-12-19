using AutoMapper;
using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using FluentValidation;
using Gateway.Api.Configuration;
using Gateway.Api.Data.Entities;
using Gateway.Api.Data.Repositories.Apis;
using Gateway.Api.Data.Repositories.Clusters;
using Gateway.Api.Data.Repositories.Config;
using Gateway.Api.Data.Repositories.Routes;
using Gateway.Api.Data.Repositories.Subscriptions;
using Gateway.Api.Services.Authorization;
using Gateway.Api.Services.Proxy;
using Microsoft.Extensions.Options;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.LoadBalancing;
using ILogger = Serilog.ILogger;

namespace Gateway.Api.Services.Config;

public sealed class GatewayConfigService(
    IGatewayConfigRepository configRepository,
    IGatewayApiRepository apiRepository,
    IGatewayRouteRepository routeRepository,
    IGatewayClusterRepository clusterRepository,
    IGatewaySubscriptionRepository subscriptionRepository,
    IProxyConfigProvider proxyConfigProvider,
    IProxyConfigValidator proxyConfigValidator,
    IValidator<ConfigValidationInput> validator,
    GatewayRuntimeState runtimeState,
    IOptions<GatewayPolicyOptions> policyOptions,
    IMapper mapper,
    ILogger logger) : IGatewayConfigService
{
    private static readonly string[] LoadBalancingPolicyNames =
    [
        LoadBalancingPolicies.PowerOfTwoChoices,
        LoadBalancingPolicies.RoundRobin,
        LoadBalancingPolicies.LeastRequests,
        LoadBalancingPolicies.Random,
        LoadBalancingPolicies.FirstAlphabetical
    ];

    public async Task<ConfigStatusModel> GetStatusAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var storedVersion = await configRepository.GetVersionAsync(cancellationToken);
            var live = proxyConfigProvider.GetConfig();
            return new ConfigStatusModel
            {
                StoredVersion = storedVersion,
                LoadedVersion = runtimeState.LoadedVersion,
                InSync = runtimeState.LoadedVersion == storedVersion,
                LastRefreshAt = runtimeState.LastRefreshAt,
                LastAttemptAt = runtimeState.LastAttemptAt,
                LastError = runtimeState.LastError,
                ApiCount = await apiRepository.CountAsync(cancellationToken),
                RouteCount = await routeRepository.CountAsync(cancellationToken),
                ClusterCount = await clusterRepository.CountAsync(cancellationToken),
                SubscriptionCount = await subscriptionRepository.CountAsync(cancellationToken),
                LiveRouteCount = live.Routes.Count,
                LiveClusterCount = live.Clusters.Count
            };
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public EffectiveConfigModel GetEffective()
    {
        var live = proxyConfigProvider.GetConfig();
        return new EffectiveConfigModel
        {
            LoadedVersion = runtimeState.LoadedVersion,
            Routes = live.Routes.OrderBy(route => route.RouteId, StringComparer.OrdinalIgnoreCase).ToList(),
            Clusters = live.Clusters.OrderBy(cluster => cluster.ClusterId, StringComparer.OrdinalIgnoreCase).ToList()
        };
    }

    public async Task<ConfigValidationModel> ValidateAsync(ConfigValidationInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await validator.ValidateAndThrowAsync(input, cancellationToken);
            var stored = ProxyConfigFactory.Build(await configRepository.ListPublishedRoutesAsync(cancellationToken));

            var clusters = stored.Clusters.ToDictionary(cluster => cluster.ClusterId, StringComparer.OrdinalIgnoreCase);
            foreach (var proposed in input.Clusters)
            {
                var cluster = mapper.Map<GatewayCluster>(proposed);
                cluster.Destinations = mapper.Map<List<GatewayDestination>>(proposed.Destinations);
                clusters[proposed.ClusterId] = ProxyConfigFactory.ToClusterConfig(cluster);
            }

            var routes = stored.Routes.ToDictionary(route => route.RouteId, StringComparer.OrdinalIgnoreCase);
            foreach (var proposed in input.Routes)
            {
                var route = mapper.Map<GatewayRoute>(proposed);
                routes[proposed.RouteId] = ProxyConfigFactory.ToRouteConfig(route, proposed.ClusterId, Guid.Empty, subscriptionRequired: false);
            }

            var errors = await proxyConfigValidator.ValidateAsync(
                new ProxyConfigSnapshot(routes.Values.ToList(), clusters.Values.ToList()),
                cancellationToken);
            logger.Here().Information("Validated gateway config dry run with {ErrorCount} errors", errors.Count);
            return new ConfigValidationModel
            {
                IsValid = errors.Count == 0,
                RouteCount = routes.Count,
                ClusterCount = clusters.Count,
                Errors = errors.ToList()
            };
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public PolicyCatalogModel GetPolicies()
    {
        var policies = policyOptions.Value;
        return new PolicyCatalogModel
        {
            AuthorizationPatterns =
            [
                GatewayPolicyName.Anonymous,
                GatewayPolicyName.Default,
                GatewayPolicyName.TenantPrefix + Tenants.Admin,
                GatewayPolicyName.TenantPrefix + Tenants.User,
                $"{GatewayPolicyName.TenantPrefix}<tenant>{GatewayPolicyName.Separator}{GatewayPolicyName.PermissionPrefix}<permission>"
            ],
            Tenants = [Tenants.Admin, Tenants.User],
            AdminPermissions = PermissionCatalog.AdminPermissions.ToList(),
            UserPermissions = PermissionCatalog.UserPermissions.ToList(),
            CorsPolicies = policies.Cors.Keys.Order(StringComparer.OrdinalIgnoreCase).ToList(),
            RateLimiterPolicies = policies.RateLimiting.Keys.Order(StringComparer.OrdinalIgnoreCase).ToList(),
            TimeoutPolicies = policies.TimeoutSeconds.Keys.Order(StringComparer.OrdinalIgnoreCase).ToList(),
            OutputCachePolicies = policies.OutputCacheSeconds.Keys.Order(StringComparer.OrdinalIgnoreCase).ToList(),
            LoadBalancingPolicies = LoadBalancingPolicyNames.ToList()
        };
    }
}
