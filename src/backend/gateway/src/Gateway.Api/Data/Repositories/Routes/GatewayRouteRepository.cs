using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Gateway.Api.Data.Repositories.Routes;

public sealed class GatewayRouteRepository(GatewayDbContext dbContext) : IGatewayRouteRepository
{
    public async Task<IReadOnlyList<GatewayRoute>> ListByApiAsync(Guid apiId, CancellationToken cancellationToken) =>
        await dbContext.Routes
            .Include(route => route.Cluster)
            .Where(route => route.ApiId == apiId)
            .OrderBy(route => route.Order)
            .ThenBy(route => route.RouteId)
            .ToListAsync(cancellationToken);

    public Task<GatewayRoute?> GetAsync(Guid apiId, Guid id, CancellationToken cancellationToken) =>
        dbContext.Routes
            .Include(route => route.Cluster)
            .FirstOrDefaultAsync(route => route.ApiId == apiId && route.Id == id, cancellationToken);

    public Task<bool> RouteIdExistsAsync(string routeId, Guid? excludeId, CancellationToken cancellationToken) =>
        dbContext.Routes.AnyAsync(route => route.RouteId == routeId && route.Id != excludeId, cancellationToken);

    public async Task<IReadOnlyList<string>> ListRouteIdsAsync(IEnumerable<string> routeIds, CancellationToken cancellationToken)
    {
        var candidates = routeIds.ToArray();
        return await dbContext.Routes
            .Where(route => candidates.Contains(route.RouteId))
            .Select(route => route.RouteId)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken) => dbContext.Routes.CountAsync(cancellationToken);

    public async Task AddAsync(GatewayRoute route, CancellationToken cancellationToken)
    {
        dbContext.Routes.Add(route);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SaveAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);

    public async Task DeleteAsync(GatewayRoute route, CancellationToken cancellationToken)
    {
        dbContext.Routes.Remove(route);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
