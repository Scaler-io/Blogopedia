using Blogopedia.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NotificationService.Application.Abstractions;

namespace NotificationService.Infrastructure.Hosting;

public sealed class NotificationStorageBootstrapper(
    IServiceScopeFactory scopeFactory,
    Serilog.ILogger logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            using var scope = scopeFactory.CreateScope();
            var history = scope.ServiceProvider.GetRequiredService<INotificationHistoryStore>();
            var templates = scope.ServiceProvider.GetRequiredService<IEmailTemplateStore>();
            await history.EnsureCreatedAsync(cancellationToken);
            await templates.EnsureSeededAsync(cancellationToken);
            logger.Here().Information("Notification storage is ready");
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
