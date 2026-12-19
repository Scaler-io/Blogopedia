namespace Gateway.Api.Services.Import;

public sealed class ReimportInput
{
    public RouteMode RouteMode { get; set; } = RouteMode.Operation;

    public string? PathPrefix { get; set; }

    public string? DefaultAuthPolicy { get; set; }

    public bool Apply { get; set; }
}
