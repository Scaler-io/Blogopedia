using Gateway.Api.Data.Entities;

namespace Gateway.Api.Data.Repositories.Config;

public interface IGatewayConfigRepository
{
    Task<long> GetVersionAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<GatewayRoute>> ListPublishedRoutesAsync(CancellationToken cancellationToken);
}
