using Blogopedia.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NotificationService.Application.Options;
using NotificationService.Application.Services;

namespace NotificationService.Infrastructure.Hosting;

public sealed class NotificationRetryHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<NotificationRetryOptions> options,
    Serilog.ILogger logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var interval = TimeSpan.FromSeconds(Math.Max(1, options.Value.ProcessIntervalSeconds));
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var processor = scope.ServiceProvider.GetRequiredService<NotificationEmailProcessor>();
                    await processor.RetryDueAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.Here().Error(ex, "Notification retry loop failed");
                }

                await Task.Delay(interval, stoppingToken);
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
