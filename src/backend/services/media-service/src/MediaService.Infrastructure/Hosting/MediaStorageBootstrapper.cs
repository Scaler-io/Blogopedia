using Blogopedia.Observability;
using MediaService.Application.Abstractions.Media;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace MediaService.Infrastructure.Hosting;

public sealed class MediaStorageBootstrapper(
    IServiceScopeFactory scopeFactory,
    ILogger logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            using var scope = scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IMediaBlobStore>().EnsureReadyAsync(cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
