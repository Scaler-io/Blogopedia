using Blogopedia.Observability;
using Gateway.Api.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ILogger = Serilog.ILogger;

namespace Gateway.Api.Data;

public sealed class GatewayDatabaseMigrator(
    IServiceScopeFactory scopeFactory,
    IOptions<GatewayDatabaseOptions> options,
    ILogger logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            if (!options.Value.MigrateOnStartup)
            {
                logger.Here().Information("Gateway database migration on startup is disabled");
                return;
            }

            await using var scope = scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<GatewayDbContext>();
            await dbContext.Database.MigrateAsync(cancellationToken);
            logger.Here().Information("Gateway database {Database} is migrated", options.Value.Name);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
