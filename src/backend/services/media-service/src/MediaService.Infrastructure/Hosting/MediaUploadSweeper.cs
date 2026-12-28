using Blogopedia.Observability;
using MediaService.Application.Abstractions.Media;
using MediaService.Application.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Serilog;

namespace MediaService.Infrastructure.Hosting;

public sealed class MediaUploadSweeper(
    IServiceScopeFactory scopeFactory,
    IOptions<MediaStorageOptions> options,
    ILogger logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.Here().MethodEntered();
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                using var scope = scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IMediaCatalogService>()
                    .SweepExpiredUploadsAsync(stoppingToken);
                await Task.Delay(TimeSpan.FromSeconds(options.Value.SweepIntervalSeconds), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
