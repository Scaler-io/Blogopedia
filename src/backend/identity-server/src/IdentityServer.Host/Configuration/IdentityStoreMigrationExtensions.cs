using Blogopedia.Observability;
using Duende.IdentityServer.EntityFramework.DbContexts;
using IdentityServer.Host.Data;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Host.Configuration;

public static class IdentityStoreMigrationExtensions
{
    public static async Task MigrateIdentityStoresAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<Serilog.ILogger>();
        logger.Here().MethodEntered();
        try
        {
            await scope.ServiceProvider.GetRequiredService<ConfigurationDbContext>().Database.MigrateAsync(cancellationToken);
            await scope.ServiceProvider.GetRequiredService<PersistedGrantDbContext>().Database.MigrateAsync(cancellationToken);
            await scope.ServiceProvider.GetRequiredService<IdentityDataProtectionDbContext>().Database.MigrateAsync(cancellationToken);
            await scope.ServiceProvider.GetRequiredService<AdminIdentityDbContext>().Database.MigrateAsync(cancellationToken);
            await scope.ServiceProvider.GetRequiredService<UserIdentityDbContext>().Database.MigrateAsync(cancellationToken);
            logger.Here().Information("Identity Server stores migrated");
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
