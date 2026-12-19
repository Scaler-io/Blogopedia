using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Gateway.Api.Data.Repositories.Config;

public sealed class GatewayConfigRepository(GatewayDbContext dbContext) : IGatewayConfigRepository
{
    public Task<long> GetVersionAsync(CancellationToken cancellationToken) =>
        dbContext.ConfigState
            .AsNoTracking()
            .Where(state => state.Id == GatewayConfigState.SingletonId)
            .Select(state => state.Version)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<GatewayRoute>> ListPublishedRoutesAsync(CancellationToken cancellationToken) =>
        await dbContext.Routes
            .AsNoTracking()
            .Where(route => route.Enabled && route.Api!.Status == ApiStatus.Published)
            .Include(route => route.Api)
            .Include(route => route.Cluster)
                .ThenInclude(cluster => cluster!.Destinations)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
}
