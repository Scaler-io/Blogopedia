using Blogopedia.Contracts.Http;

namespace Gateway.Api.Services.Routes;

public interface IRouteService
{
    Task<Result<IReadOnlyList<RouteModel>>> ListAsync(Guid apiId, CancellationToken cancellationToken);

    Task<Result<RouteModel>> GetAsync(Guid apiId, Guid id, CancellationToken cancellationToken);

    Task<Result<RouteModel>> CreateAsync(Guid apiId, RouteInput input, CancellationToken cancellationToken);

    Task<Result<RouteModel>> UpdateAsync(Guid apiId, Guid id, RouteInput input, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid apiId, Guid id, CancellationToken cancellationToken);
}
