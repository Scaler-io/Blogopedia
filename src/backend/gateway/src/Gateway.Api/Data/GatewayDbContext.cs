using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Gateway.Api.Data;

public sealed class GatewayDbContext(DbContextOptions<GatewayDbContext> options) : DbContext(options)
{
    private const string BumpVersionSql =
        "UPDATE config_state SET version = version + 1, updated_at = now() WHERE id = 1 RETURNING version AS \"Value\"";

    public DbSet<GatewayApi> Apis => Set<GatewayApi>();

    public DbSet<GatewayCluster> Clusters => Set<GatewayCluster>();

    public DbSet<GatewayDestination> Destinations => Set<GatewayDestination>();

    public DbSet<GatewayRoute> Routes => Set<GatewayRoute>();

    public DbSet<GatewaySubscription> Subscriptions => Set<GatewaySubscription>();

    public DbSet<GatewaySubscriptionApi> SubscriptionApis => Set<GatewaySubscriptionApi>();

    public DbSet<GatewaySubscriptionKey> SubscriptionKeys => Set<GatewaySubscriptionKey>();

    public DbSet<GatewayConfigState> ConfigState => Set<GatewayConfigState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GatewayDbContext).Assembly);
        modelBuilder.UseSnakeCaseNames();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new NotSupportedException("Use SaveChangesAsync so the gateway config version is bumped atomically.");

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ChangeTracker.DetectChanges();
        var changed = ChangeTracker.Entries()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Where(entry => entry.Entity is not GatewayConfigState)
            .ToList();

        if (changed.Count == 0)
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        var transaction = Database.CurrentTransaction is null
            ? await Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var version = (await Database.SqlQueryRaw<long>(BumpVersionSql).ToListAsync(cancellationToken))[0];
            foreach (var entry in changed)
            {
                if (entry.State != EntityState.Deleted && entry.Entity is IVersionedConfigEntity versioned)
                {
                    versioned.ConfigVersion = version;
                }
            }

            var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return result;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }
}
