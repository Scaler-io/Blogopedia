using Blogopedia.Observability;
using Gateway.Api.Configuration;
using Gateway.Api.Data.Repositories.Config;
using Gateway.Api.Data.Repositories.Subscriptions;
using Gateway.Api.Services.Subscriptions;
using Microsoft.Extensions.Options;
using Yarp.ReverseProxy.Configuration;
using ILogger = Serilog.ILogger;

namespace Gateway.Api.Services.Proxy;

public sealed class GatewayConfigRefreshService(
    IServiceScopeFactory scopeFactory,
    InMemoryConfigProvider configProvider,
    IProxyConfigValidator configValidator,
    SubscriptionKeyStore keyStore,
    GatewayRuntimeState runtimeState,
    IOptions<ConfigRefreshOptions> options,
    TimeProvider timeProvider,
    ILogger logger) : BackgroundService, IGatewayConfigRefresher
{
    private readonly SemaphoreSlim _refreshGate = new(1, 1);

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await RefreshAsync(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        await _refreshGate.WaitAsync(cancellationToken);
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var configRepository = scope.ServiceProvider.GetRequiredService<IGatewayConfigRepository>();
            var version = await configRepository.GetVersionAsync(cancellationToken);
            if (version == runtimeState.LoadedVersion)
            {
                runtimeState.Checked(timeProvider.GetUtcNow());
                return;
            }

            var routes = await configRepository.ListPublishedRoutesAsync(cancellationToken);
            var snapshot = ProxyConfigFactory.Build(routes);
            var errors = await configValidator.ValidateAsync(snapshot, cancellationToken);
            if (errors.Count > 0)
            {
                var message = string.Join(" ", errors);
                runtimeState.Failed(message, timeProvider.GetUtcNow());
                logger.Here().Error("Gateway config version {Version} is invalid and was not loaded: {Errors}", version, message);
                return;
            }

            var subscriptionRepository = scope.ServiceProvider.GetRequiredService<IGatewaySubscriptionRepository>();
            var subscriptions = await subscriptionRepository.ListForKeySnapshotAsync(cancellationToken);

            configProvider.Update(snapshot.Routes, snapshot.Clusters);
            keyStore.Replace(subscriptions);
            runtimeState.Loaded(version, timeProvider.GetUtcNow());
            logger.Here().Information(
                "Loaded gateway config version {Version} with {RouteCount} routes, {ClusterCount} clusters, and {KeyCount} subscription keys",
                version,
                snapshot.Routes.Count,
                snapshot.Clusters.Count,
                keyStore.Count);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            runtimeState.Failed(exception.Message, timeProvider.GetUtcNow());
            logger.Here().Error(exception, "Gateway config refresh failed; keeping the last good config");
        }
        finally
        {
            _refreshGate.Release();
            logger.Here().MethodExited();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, options.Value.IntervalSeconds));
        using var timer = new PeriodicTimer(interval, timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RefreshAsync(stoppingToken);
        }
    }

    public override void Dispose()
    {
        _refreshGate.Dispose();
        base.Dispose();
    }
}
