using Gateway.Api.Data.Entities;

namespace Gateway.Api.Data.Repositories.Routes;

public interface IGatewayRouteRepository
{
    Task<IReadOnlyList<GatewayRoute>> ListByApiAsync(Guid apiId, CancellationToken cancellationToken);

    Task<GatewayRoute?> GetAsync(Guid apiId, Guid id, CancellationToken cancellationToken);

    Task<bool> RouteIdExistsAsync(string routeId, Guid? excludeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> ListRouteIdsAsync(IEnumerable<string> routeIds, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    Task AddAsync(GatewayRoute route, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);

    Task DeleteAsync(GatewayRoute route, CancellationToken cancellationToken);
}
