using Blogopedia.Observability;
using Serilog.Events;

namespace NotificationDispatcherWorker;

public class Worker(Serilog.ILogger logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.Here().MethodEntered();
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                if (logger.IsEnabled(LogEventLevel.Information))
                {
                    logger.Here().Information("Worker running at: {time}", DateTimeOffset.Now);
                }

                await Task.Delay(1000, stoppingToken);
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
