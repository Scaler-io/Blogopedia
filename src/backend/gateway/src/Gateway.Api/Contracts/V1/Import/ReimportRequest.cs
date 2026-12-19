using Gateway.Api.Services.Import;

namespace Gateway.Api.Contracts.V1.Import;

public sealed class ReimportRequest
{
    public RouteMode RouteMode { get; set; } = RouteMode.Operation;

    public string? PathPrefix { get; set; }

    public string? DefaultAuthPolicy { get; set; }

    public bool Apply { get; set; }
}
