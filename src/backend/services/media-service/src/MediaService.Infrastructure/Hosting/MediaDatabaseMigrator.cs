using Blogopedia.Observability;
using MediaService.Infrastructure.Options;
using MediaService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;
using Serilog;

namespace MediaService.Infrastructure.Hosting;

public sealed class MediaDatabaseMigrator(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IOptions<MediaDatabaseOptions> options,
    ILogger logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            if (!options.Value.MigrateOnStartup)
            {
                return;
            }

            await EnsureDatabaseAsync(cancellationToken);
            await using var scope = scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<MediaDbContext>();
            await dbContext.Database.MigrateAsync(cancellationToken);
            logger.Here().Information("Media database {Database} is ready", options.Value.Name);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task EnsureDatabaseAsync(CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(MediaConnectionStringResolver.Admin(configuration));
        await connection.OpenAsync(cancellationToken);
        await using var exists = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", connection);
        exists.Parameters.AddWithValue("name", options.Value.Name);
        var found = await exists.ExecuteScalarAsync(cancellationToken);
        if (found is not null)
        {
            return;
        }

        if (options.Value.Name.Any(character => !char.IsLetterOrDigit(character) && character != '_'))
        {
            throw new InvalidOperationException("Media database name is invalid.");
        }

        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{options.Value.Name}\"", connection);
        await create.ExecuteNonQueryAsync(cancellationToken);
    }
}
