using Gateway.Api.Contracts.V1.Routes;

namespace Gateway.Api.Contracts.V1.Import;

public sealed class ReimportDiffResponse
{
    public Guid ApiId { get; set; }

    public bool Applied { get; set; }

    public List<RouteRequest> Added { get; set; } = [];

    public List<RouteResponse> Removed { get; set; } = [];

    public List<string> Unchanged { get; set; } = [];

    public List<string> Warnings { get; set; } = [];
}
